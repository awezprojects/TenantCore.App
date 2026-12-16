using MediatR;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdBabies.Translators;
using TenantCore.Application.Features.IpdNotes.Translators;
using TenantCore.Application.Features.IpdClinicalRecords.Queries;
using TenantCore.Application.Features.IpdClinicalRecords.Translators;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Exceptions;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Shared.Enums;

namespace TenantCore.Application.Features.IpdClinicalRecords.Handlers;

public sealed class GetIpdDischargeCardHandler(
    IIpdRegistrationRepository registrationRepository,
    IIpdClinicalRecordRepository clinicalRecordRepository,
    IDoctorProfileRepository doctorProfileRepository,
    IIpdBabyRecordRepository babyRepository,
    IIpdLabResultRepository labResultRepository,
    IApplicationAccessValidator accessValidator)
    : IRequestHandler<GetIpdDischargeCardQuery, IpdDischargeCardDto>
{
    public async Task<IpdDischargeCardDto> Handle(GetIpdDischargeCardQuery request, CancellationToken cancellationToken)
    {
        if (!accessValidator.CanAccess(request.ApplicationId))
            throw new UnauthorizedAccessException("Access denied.");

        var registration = await registrationRepository.GetForClinicAsync(request.IpdRegistrationId, request.ApplicationId, cancellationToken)
            ?? throw new NotFoundException(nameof(IpdRegistration), request.IpdRegistrationId);

        // A card can only be printed from a saved record (a draft is fine).
        var record = await clinicalRecordRepository.GetByRegistrationAsync(
                registration.Id, request.ApplicationId, tracking: false, cancellationToken)
            ?? throw new NotFoundException(nameof(IpdClinicalRecord), registration.Id);

        var doctorProfile = await doctorProfileRepository.GetByUserIdAsync(record.DoctorUserId, cancellationToken);
        var babies = await babyRepository.ListForRegistrationAsync(registration.Id, request.ApplicationId, cancellationToken);

        // Default card type: Delivery once the admission has a baby record, otherwise Normal.
        var cardType = request.CardType ?? (babies.Count > 0 ? DischargeCardType.Delivery : DischargeCardType.Normal);

        // spec §4: the investigation values follow the card.
        var labRows = await labResultRepository.ListForRegistrationAsync(registration.Id, request.ApplicationId, ct: cancellationToken);

        return IpdDischargeCardTranslator.ToDto(
            registration, record, doctorProfile, cardType, IpdBabyTranslator.ToCardBabies(babies)) with
        {
            Investigations = IpdExtendedNoteTranslator.ToSetDtos(labRows)
        };
    }
}
