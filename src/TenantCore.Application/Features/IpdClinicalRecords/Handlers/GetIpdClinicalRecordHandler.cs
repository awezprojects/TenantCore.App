using MediatR;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdClinicalRecords.Queries;
using TenantCore.Application.Features.IpdClinicalRecords.Translators;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Exceptions;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Application.Features.IpdClinicalRecords.Handlers;

public sealed class GetIpdClinicalRecordHandler(
    IIpdRegistrationRepository registrationRepository,
    IIpdClinicalRecordRepository clinicalRecordRepository,
    IPregnancyTenureRepository pregnancyTenureRepository,
    IApplicationAccessValidator accessValidator)
    : IRequestHandler<GetIpdClinicalRecordQuery, IpdClinicalRecordDto>
{
    public async Task<IpdClinicalRecordDto> Handle(GetIpdClinicalRecordQuery request, CancellationToken cancellationToken)
    {
        if (!accessValidator.CanAccess(request.ApplicationId))
            throw new UnauthorizedAccessException("Access denied.");

        var registration = await registrationRepository.GetForClinicAsync(request.IpdRegistrationId, request.ApplicationId, cancellationToken)
            ?? throw new NotFoundException(nameof(IpdRegistration), request.IpdRegistrationId);

        var record = await clinicalRecordRepository.GetByRegistrationAsync(
            registration.Id, request.ApplicationId, tracking: false, cancellationToken);

        if (record is not null)
            return IpdClinicalRecordTranslator.ToDto(record);

        var activeTenure = await pregnancyTenureRepository.GetActiveForPatientAsync(
            registration.PatientId, request.ApplicationId, cancellationToken);

        return IpdClinicalRecordTranslator.ToTemplateDto(
            registration, activeTenure, DateOnly.FromDateTime(DateTime.Now));
    }
}
