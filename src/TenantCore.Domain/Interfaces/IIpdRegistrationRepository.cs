using TenantCore.Domain.Entities;

namespace TenantCore.Domain.Interfaces;

public interface IIpdRegistrationRepository : IClinicRepository<IpdRegistration>
{
    Task<(IEnumerable<IpdRegistration> Items, int Total)> GetPagedAsync(
        Guid applicationId, int page, int pageSize, string? search, CancellationToken ct = default);

    Task<string> GetNextAdmissionNumberAsync(Guid applicationId, CancellationToken ct = default);
    Task<bool> HasActiveAdmissionAsync(Guid patientId, Guid applicationId, CancellationToken ct = default);
    Task<IEnumerable<IpdRegistration>> GetDischargesByDateRangeAsync(DateTime fromUtc, DateTime toUtc, Guid applicationId, CancellationToken ct = default);

    /// <summary>
    /// ipd-clinical-flow: the registration (with Patient) ONLY if it belongs to
    /// <paramref name="applicationId"/> — a cross-clinic id returns null, so callers surface it
    /// as 404. Read-only (no tracking): the IPD clinical handlers never mutate the registration.
    /// </summary>
    Task<IpdRegistration?> GetForClinicAsync(Guid id, Guid applicationId, CancellationToken ct = default);

    /// <summary>
    /// ipd-clinical-flow (DEF-IPDC-09): true only if the registration exists in
    /// <paramref name="applicationId"/>. A cheap existence check for the list reads, which must
    /// answer 404 (not an empty list) for an unknown or other-clinic admission.
    /// </summary>
    Task<bool> ExistsForClinicAsync(Guid id, Guid applicationId, CancellationToken ct = default);

    /// <summary>
    /// ipd-clinical-flow register: either every currently-admitted registration
    /// (<paramref name="currentlyAdmitted"/> = true, dates ignored) or every registration admitted
    /// in [<paramref name="fromUtc"/>, <paramref name="toUtc"/>), optionally for one patient.
    /// Cancelled admissions are excluded. Includes Patient; no tracking.
    /// </summary>
    Task<IReadOnlyList<IpdRegistration>> GetRegisterAsync(
        Guid applicationId, DateTime? fromUtc, DateTime? toUtc, bool currentlyAdmitted, Guid? patientId,
        CancellationToken ct = default);
}
