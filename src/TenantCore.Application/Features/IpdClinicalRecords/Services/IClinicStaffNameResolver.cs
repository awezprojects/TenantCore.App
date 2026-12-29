namespace TenantCore.Application.Features.IpdClinicalRecords.Services;

/// <summary>
/// ipd-clinical-flow D13: the access token carries no display-name claim (only the user id and
/// email), and a name sent by the client could be forged. The author name stored on every IPD
/// note / addendum / finalize is therefore resolved here, server-side, from the clinic's Auth
/// staff directory using the JWT user id — and snapshotted, so it survives later deactivation.
/// </summary>
public interface IClinicStaffNameResolver
{
    /// <summary>
    /// The user's full name in this clinic, or <see cref="ClinicStaffNameResolver.FallbackName"/>
    /// when Auth is unreachable or the user is not on the roster. Never throws for a lookup
    /// failure — a clinical note must not be lost because a display name could not be fetched.
    /// </summary>
    Task<string> GetDisplayNameAsync(Guid applicationId, Guid userId, CancellationToken ct = default);
}
