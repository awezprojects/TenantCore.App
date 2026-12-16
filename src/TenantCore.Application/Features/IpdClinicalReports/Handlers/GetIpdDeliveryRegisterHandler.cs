using MediatR;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdClinicalRecords.Translators;
using TenantCore.Application.Features.IpdClinicalReports.Queries;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Application.Features.IpdClinicalReports.Handlers;

public sealed class GetIpdDeliveryRegisterHandler(
    IIpdBabyRecordRepository babyRepository,
    IIpdClinicalRecordRepository clinicalRecordRepository,
    IApplicationAccessValidator accessValidator)
    : IRequestHandler<GetIpdDeliveryRegisterQuery, IReadOnlyList<IpdDeliveryRegisterRowDto>>
{
    public async Task<IReadOnlyList<IpdDeliveryRegisterRowDto>> Handle(GetIpdDeliveryRegisterQuery request, CancellationToken cancellationToken)
    {
        if (!accessValidator.CanAccess(request.ApplicationId))
            throw new UnauthorizedAccessException("Access denied.");

        var deliveries = await babyRepository.GetDeliveriesInRangeAsync(request.FromUtc, request.ToUtc, request.ApplicationId, cancellationToken);

        // The mother's age as recorded on each delivery's clinical record, falling back to the DOB.
        var recordedAges = await clinicalRecordRepository.GetPatientAgesForRegistrationsAsync(
            deliveries.Select(d => d.Admission.Id), request.ApplicationId, cancellationToken);
        var today = DateOnly.FromDateTime(DateTime.Now);

        return deliveries.Select(d =>
        {
            var mother = d.Admission.Patient;
            return new IpdDeliveryRegisterRowDto(
                IpdRegistrationId: d.Admission.Id,
                AdmissionNumber: d.Admission.AdmissionNumber,
                MotherPatientId: d.Baby.MotherPatientId,
                MotherName: mother is null ? string.Empty : $"{mother.FirstName} {mother.LastName}".Trim(),
                MotherAgeYears: recordedAges.TryGetValue(d.Admission.Id, out var age)
                    ? age
                    : IpdClinicalRecordTranslator.ComputeAgeYears(mother?.DateOfBirth, today),
                MotherPhoneNumber: mother?.PhoneNumber ?? string.Empty,
                MotherAddress: mother?.Address,
                BabyId: d.Baby.Id,
                BabyOrder: d.Baby.BabyOrder,
                Sex: d.Baby.Sex,
                BirthDateTime: d.Baby.BirthDateTime,
                WeightGrams: d.Baby.WeightGrams,
                ModeOfBirth: d.Baby.ModeOfBirth,
                MctsNumber: d.Baby.MctsNumber,
                CertificateNumber: d.Baby.CertificateNumber);
        }).ToList();
    }
}
