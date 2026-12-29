using MediatR;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdClinicalReports.Queries;
using TenantCore.Application.Features.IpdClinicalReports.Translators;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Application.Features.IpdClinicalReports.Handlers;

public sealed class GetIpdAdmissionRegisterHandler(
    IIpdRegistrationRepository registrationRepository,
    IIpdClinicalRecordRepository clinicalRecordRepository,
    IApplicationAccessValidator accessValidator)
    : IRequestHandler<GetIpdAdmissionRegisterQuery, IReadOnlyList<IpdAdmissionRegisterRowDto>>
{
    public async Task<IReadOnlyList<IpdAdmissionRegisterRowDto>> Handle(
        GetIpdAdmissionRegisterQuery request, CancellationToken cancellationToken)
    {
        if (!accessValidator.CanAccess(request.ApplicationId))
            throw new UnauthorizedAccessException("Access denied.");

        var registrations = await registrationRepository.GetRegisterAsync(
            request.ApplicationId, request.FromUtc, request.ToUtc, request.CurrentlyAdmitted, request.PatientId, cancellationToken);

        var statuses = await clinicalRecordRepository.GetStatusesForRegistrationsAsync(
            registrations.Select(r => r.Id), request.ApplicationId, cancellationToken);

        var today = DateOnly.FromDateTime(DateTime.Now);
        return registrations
            .Select(r => IpdClinicalReportTranslator.ToAdmissionRow(
                r, statuses.TryGetValue(r.Id, out var status) ? status : null, today))
            .ToList();
    }
}
