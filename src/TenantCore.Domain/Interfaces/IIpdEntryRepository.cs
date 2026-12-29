using TenantCore.Domain.Common;

namespace TenantCore.Domain.Interfaces;

/// <summary>
/// ipd-clinical-flow D2: one repository contract for every repeatable IPD entry type, registered
/// once as an open generic. Every read filters on BOTH the admission and the clinic, and soft-
/// deleted rows are never returned.
/// </summary>
public interface IIpdEntryRepository<TEntry> : IClinicRepository<TEntry> where TEntry : IpdEntryBase
{
    public const int MaxRows = 2000;

    /// <summary>Entries of one admission ordered by RecordedAt (optionally within [from, to)), untracked, capped at <see cref="MaxRows"/>.</summary>
    Task<IReadOnlyList<TEntry>> ListForRegistrationAsync(
        Guid ipdRegistrationId, Guid applicationId, DateTime? fromUtc = null, DateTime? toUtc = null, CancellationToken ct = default);

    /// <summary>
    /// One entry, TRACKED for an update/delete — null when it does not exist, is deleted, belongs to
    /// another admission (an id from admission A can never be edited through admission B's route)
    /// or to another clinic.
    /// </summary>
    Task<TEntry?> GetForRegistrationAsync(Guid id, Guid ipdRegistrationId, Guid applicationId, CancellationToken ct = default);
}

/// <summary>Lab values are edited as sets (all rows sharing a ResultSetId).</summary>
public interface IIpdLabResultRepository : IIpdEntryRepository<Entities.IpdLabResult>
{
    /// <summary>Every live row of one set, TRACKED — empty when the set is unknown, deleted, or in another admission/clinic.</summary>
    Task<IReadOnlyList<Entities.IpdLabResult>> GetSetForRegistrationAsync(
        Guid resultSetId, Guid ipdRegistrationId, Guid applicationId, CancellationToken ct = default);
}
