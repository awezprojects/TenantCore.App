using MediatR;
using TenantCore.Application.Features.IpdClinicalRecords.Commands;
using TenantCore.Application.Features.IpdClinicalRecords.Services;
using TenantCore.Application.Features.IpdClinicalRecords.Translators;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Application.Features.IpdClinicalRecords.Handlers;

public sealed class SaveIpdClinicalRecordHandler(
    IIpdClinicalWriteGuard writeGuard,
    IIpdClinicalRecordRepository clinicalRecordRepository)
    : IRequestHandler<SaveIpdClinicalRecordCommand, IpdClinicalRecordDto>
{
    public const string AlreadyCreatedMessage =
        "A clinical record was already saved for this admission by someone else — reload it and try again.";

    public async Task<IpdClinicalRecordDto> Handle(SaveIpdClinicalRecordCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(
            request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Record, cancellationToken);

        var body = request.Request;
        var record = await clinicalRecordRepository.GetByRegistrationAsync(
            registration.Id, request.ApplicationId, tracking: true, cancellationToken);
        var isNew = record is null;

        if (record is null)
        {
            // The treating doctor is always copied from the admission, never from the request.
            record = IpdClinicalRecord.Create(
                request.ApplicationId, registration.Id, registration.PatientId,
                registration.DoctorUserId, registration.DoctorName);
        }
        else
        {
            // D10: the client opened the "new record" template but someone else saved first.
            if (string.IsNullOrEmpty(body.RowVersion))
                throw new InvalidOperationException(AlreadyCreatedMessage);

            clinicalRecordRepository.SetExpectedRowVersion(record, Convert.FromBase64String(body.RowVersion));
        }

        record.UpdateDetails(
            registration.DoctorUserId,
            registration.DoctorName,
            body.PatientAgeYears,
            body.RelativeName,
            body.RelativeRelation,
            body.Lmp,
            body.EddByLmp,
            body.EddByUsg,
            body.MenstrualHistory,
            body.PostNatalPeriod,
            body.DischargeType,
            body.PlannedDischargeAt);

        record.ReplaceItems((body.Items ?? []).Select(i => (i.Section, i.Value)));

        if (isNew)
        {
            record.SetCreatedBy(request.UserId.ToString());
            await clinicalRecordRepository.AddAsync(record, cancellationToken);
        }
        else
        {
            // Tracked graph: no Update() call — that would mark the new child items Modified
            // instead of Added. Change tracking picks up the edits and the orphaned old items.
            record.SetUpdatedBy(request.UserId.ToString());
        }

        await clinicalRecordRepository.SaveChangesAsync(cancellationToken);
        return IpdClinicalRecordTranslator.ToDto(record);
    }
}
