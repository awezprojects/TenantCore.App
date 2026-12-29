using TenantCore.Application.Common;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Exceptions;
using TenantCore.Domain.Interfaces;

namespace TenantCore.Application.Features.IpdClinicalRecords.Services;

public sealed class IpdAdmissionReadGuard(
    IIpdRegistrationRepository registrationRepository,
    IApplicationAccessValidator accessValidator) : IIpdAdmissionReadGuard
{
    public async Task EnsureVisibleAsync(Guid ipdRegistrationId, Guid applicationId, CancellationToken ct = default)
    {
        if (!accessValidator.CanAccess(applicationId))
            throw new UnauthorizedAccessException("Access denied.");

        // Filtered by clinic: an id from another clinic is indistinguishable from a missing one.
        if (!await registrationRepository.ExistsForClinicAsync(ipdRegistrationId, applicationId, ct))
            throw new NotFoundException(nameof(IpdRegistration), ipdRegistrationId);
    }
}
