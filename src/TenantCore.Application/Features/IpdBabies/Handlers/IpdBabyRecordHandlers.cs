using MediatR;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdBabies.Commands;
using TenantCore.Application.Features.IpdBabies.Queries;
using TenantCore.Application.Features.IpdBabies.Translators;
using TenantCore.Application.Features.IpdClinicalRecords.Services;
using TenantCore.Application.Features.IpdNotes.Services;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Exceptions;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Shared.Enums;

namespace TenantCore.Application.Features.IpdBabies.Handlers;

public sealed class CreateIpdBabyRecordHandler(
    IIpdClinicalWriteGuard writeGuard,
    IIpdBabyRecordRepository babyRepository,
    IPregnancyTenureRepository pregnancyTenureRepository)
    : IRequestHandler<CreateIpdBabyRecordCommand, IpdBabyRecordDto>
{
    public async Task<IpdBabyRecordDto> Handle(CreateIpdBabyRecordCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(
            request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Baby, cancellationToken);
        var r = request.Request;
        var birthUtc = IpdEntryRules.ValidRecordedAt(
            r.BirthDateTime, registration, beforeAdmissionAllowance: IpdEntryRules.BirthBeforeAdmissionAllowance);

        // DEF-IPDC-02: the limit counts LIVE babies only. Deleted rows used to count, so an admission
        // whose babies had all been deleted could not record a baby at all.
        var liveBabies = await babyRepository.ListForRegistrationAsync(registration.Id, request.ApplicationId, cancellationToken);
        if (liveBabies.Count >= IpdBabyRecord.MaxBabiesPerAdmission)
            throw new InvalidOperationException($"An admission can have at most {IpdBabyRecord.MaxBabiesPerAdmission} baby records.");
        var isFirstBaby = liveBabies.Count == 0;

        // A live baby's number never changes ("Baby 2" stays Baby 2). A new baby takes the lowest
        // number no live baby holds, so a deleted entry's number is reused and the numbers stay
        // 1–9 (CK_IpdBabyRecords_BabyOrder) and never read "Baby 3 of 2" on a certificate.
        var babyOrder = Enumerable.Range(1, IpdBabyRecord.MaxBabiesPerAdmission)
            .First(order => liveBabies.All(b => b.BabyOrder != order));

        // The mother is always the admitted patient — never taken from the request.
        var baby = IpdBabyRecord.Create(
            request.ApplicationId, registration.Id, registration.PatientId, babyOrder,
            r.Sex, birthUtc, r.WeightGrams, r.ModeOfBirth, r.MctsNumber, r.PrintOnCard, request.UserId);
        await babyRepository.AddAsync(baby, cancellationToken);

        // D11: the delivery ends the pregnancy — close the mother's active tenure (first baby only),
        // in the same transaction, so she leaves the EDD-overdue list.
        if (r.ClosePregnancyTenure && isFirstBaby)
        {
            var tenure = await pregnancyTenureRepository.GetActiveForPatientAsync(registration.PatientId, request.ApplicationId, cancellationToken);
            if (tenure is not null)
            {
                tenure.Status = PregnancyTenureStatus.Closed;
                tenure.Outcome = PregnancyOutcome.Delivered;
                tenure.ClosedAt = DateTime.UtcNow;
                tenure.Notes ??= $"Closed on delivery — IPD admission {registration.AdmissionNumber}.";
                pregnancyTenureRepository.Update(tenure);
            }
        }

        await babyRepository.SaveChangesAsync(cancellationToken);
        return IpdBabyTranslator.ToDto(baby);
    }
}

public sealed class UpdateIpdBabyRecordHandler(IIpdClinicalWriteGuard writeGuard, IIpdBabyRecordRepository babyRepository)
    : IRequestHandler<UpdateIpdBabyRecordCommand, IpdBabyRecordDto>
{
    public async Task<IpdBabyRecordDto> Handle(UpdateIpdBabyRecordCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(
            request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Baby, cancellationToken);
        var baby = await babyRepository.GetForRegistrationAsync(request.BabyId, registration.Id, request.ApplicationId, cancellationToken)
            ?? throw new NotFoundException(nameof(IpdBabyRecord), request.BabyId);
        var r = request.Request;
        var birthUtc = IpdEntryRules.ValidRecordedAt(
            r.BirthDateTime, registration, beforeAdmissionAllowance: IpdEntryRules.BirthBeforeAdmissionAllowance);

        // Throws InvalidOperationException (409) if a certificate locks the changed facts (D7).
        baby.Update(r.Sex, birthUtc, r.WeightGrams, r.ModeOfBirth, r.MctsNumber, r.PrintOnCard, request.UserId);

        await babyRepository.SaveChangesAsync(cancellationToken);
        return IpdBabyTranslator.ToDto(baby);
    }
}

public sealed class DeleteIpdBabyRecordHandler(IIpdClinicalWriteGuard writeGuard, IIpdBabyRecordRepository babyRepository)
    : IRequestHandler<DeleteIpdBabyRecordCommand>
{
    public async Task Handle(DeleteIpdBabyRecordCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(
            request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Baby, cancellationToken);
        var baby = await babyRepository.GetForRegistrationAsync(request.BabyId, registration.Id, request.ApplicationId, cancellationToken)
            ?? throw new NotFoundException(nameof(IpdBabyRecord), request.BabyId);

        // Soft delete; refused (409) while a certificate is issued.
        baby.MarkDeleted(request.UserId);
        await babyRepository.SaveChangesAsync(cancellationToken);
    }
}

public sealed class GetIpdBabyRecordsHandler(IIpdBabyRecordRepository babyRepository, IIpdAdmissionReadGuard readGuard)
    : IRequestHandler<GetIpdBabyRecordsQuery, IReadOnlyList<IpdBabyRecordDto>>
{
    public async Task<IReadOnlyList<IpdBabyRecordDto>> Handle(GetIpdBabyRecordsQuery request, CancellationToken cancellationToken)
    {
        // DEF-IPDC-09: unknown or other-clinic admission → 404, not 200 with an empty list.
        await readGuard.EnsureVisibleAsync(request.IpdRegistrationId, request.ApplicationId, cancellationToken);

        var babies = await babyRepository.ListForRegistrationAsync(request.IpdRegistrationId, request.ApplicationId, cancellationToken);
        return babies.Select(IpdBabyTranslator.ToDto).ToList();
    }
}
