using TenantCore.Domain.Entities;
using TenantCore.Shared.Enums;

namespace TenantCore.Domain.Interfaces;

public interface IIpdClinicalRecordRepository : IClinicRepository<IpdClinicalRecord>
{
    /// <summary>
    /// The record (with items and addenda) for one admission, filtered by clinic. Tracked when
    /// <paramref name="tracking"/> is true — write handlers mutate the tracked graph and then call
    /// <see cref="IRepository{T}.SaveChangesAsync"/> WITHOUT calling Update (Update would mark new
    /// child rows Modified instead of Added).
    /// </summary>
    Task<IpdClinicalRecord?> GetByRegistrationAsync(
        Guid ipdRegistrationId, Guid applicationId, bool tracking, CancellationToken ct = default);

    /// <summary>Record status per admission, for the register (admissions with no record are absent).</summary>
    Task<Dictionary<Guid, IpdClinicalRecordStatus>> GetStatusesForRegistrationsAsync(
        IEnumerable<Guid> ipdRegistrationIds, Guid applicationId, CancellationToken ct = default);

    /// <summary>The patient age recorded on each admission's clinical record (only admissions where one is recorded).</summary>
    Task<Dictionary<Guid, int>> GetPatientAgesForRegistrationsAsync(
        IEnumerable<Guid> ipdRegistrationIds, Guid applicationId, CancellationToken ct = default);

    /// <summary>
    /// D10: makes the next save fail with a 409 if the row changed since the client read
    /// <paramref name="rowVersion"/> (sets EF's original concurrency value on a tracked record).
    /// </summary>
    void SetExpectedRowVersion(IpdClinicalRecord record, byte[] rowVersion);
}
