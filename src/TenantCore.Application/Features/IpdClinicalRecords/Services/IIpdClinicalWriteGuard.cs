using TenantCore.Domain.Entities;

namespace TenantCore.Application.Features.IpdClinicalRecords.Services;

public enum IpdClinicalWriteKind
{
    // The clinical record itself (and its addenda). The record's own Draft/Finalized rule is
    // enforced by the IpdClinicalRecord aggregate, so the guard only checks the admission.
    Record = 1,
    // Repeatable notes/charts and baby records — locked once the clinical record is finalized.
    Note = 2,
    Baby = 3,
    // Uploaded documents — still allowed after finalize (outside reports arrive late).
    Document = 4
}

/// <summary>
/// ipd-clinical-flow D6: the ONE place the IPD clinical edit window is enforced. Every write
/// handler in the feature calls this first. Returns the (untracked) registration with Patient.
/// <list type="bullet">
/// <item>Registration missing or in another clinic → <c>NotFoundException</c> (404)</item>
/// <item>Registration Cancelled → <c>InvalidOperationException</c> (409)</item>
/// <item>Note/Baby write while the clinical record is Finalized → 409</item>
/// </list>
/// </summary>
public interface IIpdClinicalWriteGuard
{
    Task<IpdRegistration> EnsureWritableAsync(
        Guid ipdRegistrationId, Guid applicationId, IpdClinicalWriteKind kind, CancellationToken ct = default);
}
