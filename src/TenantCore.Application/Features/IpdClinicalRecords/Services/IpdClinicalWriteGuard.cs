using TenantCore.Application.Common;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Exceptions;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Enums;

namespace TenantCore.Application.Features.IpdClinicalRecords.Services;

public sealed class IpdClinicalWriteGuard(
    IIpdRegistrationRepository registrationRepository,
    IIpdClinicalRecordRepository clinicalRecordRepository,
    IApplicationAccessValidator accessValidator) : IIpdClinicalWriteGuard
{
    public const string CancelledMessage =
        "This admission was cancelled — its clinical record is read-only.";
    public const string FinalizedMessage =
        "The clinical record is finalized, so this admission is locked. Add an addendum to the clinical record instead.";

    public async Task<IpdRegistration> EnsureWritableAsync(
        Guid ipdRegistrationId, Guid applicationId, IpdClinicalWriteKind kind, CancellationToken ct = default)
    {
        if (!accessValidator.CanAccess(applicationId))
            throw new UnauthorizedAccessException("Access denied.");

        // Filtered by clinic: an id from another clinic is indistinguishable from a missing one.
        var registration = await registrationRepository.GetForClinicAsync(ipdRegistrationId, applicationId, ct)
            ?? throw new NotFoundException(nameof(IpdRegistration), ipdRegistrationId);

        if (registration.Status == IpdStatus.Cancelled)
            throw new InvalidOperationException(CancelledMessage);

        if (kind is IpdClinicalWriteKind.Note or IpdClinicalWriteKind.Baby)
        {
            var statuses = await clinicalRecordRepository.GetStatusesForRegistrationsAsync(
                [ipdRegistrationId], applicationId, ct);

            if (statuses.TryGetValue(ipdRegistrationId, out var status) && status == IpdClinicalRecordStatus.Finalized)
                throw new InvalidOperationException(FinalizedMessage);
        }

        return registration;
    }
}
