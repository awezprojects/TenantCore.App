namespace TenantCore.Application.Features.IpdClinicalRecords.Services;

/// <summary>
/// ipd-clinical-flow (DEF-IPDC-09): the read-side counterpart of <see cref="IIpdClinicalWriteGuard"/>.
/// Every IPD clinical LIST read (notes, charts, lab sets, babies, documents) calls this first, so an
/// unknown admission, or one from another clinic, answers 404 like the single-item reads do,
/// instead of 200 with an empty list.
/// <list type="bullet">
/// <item>Caller cannot access the clinic → <c>UnauthorizedAccessException</c> (401)</item>
/// <item>Registration missing or in another clinic → <c>NotFoundException</c> (404)</item>
/// </list>
/// </summary>
public interface IIpdAdmissionReadGuard
{
    Task EnsureVisibleAsync(Guid ipdRegistrationId, Guid applicationId, CancellationToken ct = default);
}
