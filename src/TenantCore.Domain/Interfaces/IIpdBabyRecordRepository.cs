using TenantCore.Domain.Entities;
using TenantCore.Shared.Enums;

namespace TenantCore.Domain.Interfaces;

public interface IIpdBabyRecordRepository : IClinicRepository<IpdBabyRecord>
{
    /// <summary>The admission's babies (not deleted), in BabyOrder, untracked, filtered by clinic.</summary>
    Task<IReadOnlyList<IpdBabyRecord>> ListForRegistrationAsync(Guid ipdRegistrationId, Guid applicationId, CancellationToken ct = default);

    /// <summary>One baby, TRACKED — null when deleted or not in this admission and clinic.</summary>
    Task<IpdBabyRecord?> GetForRegistrationAsync(Guid id, Guid ipdRegistrationId, Guid applicationId, CancellationToken ct = default);

    /// <summary>Babies born in [from, to) in this clinic (not deleted), each with its admission (and the mother as Patient).</summary>
    Task<IReadOnlyList<(IpdBabyRecord Baby, IpdRegistration Admission)>> GetDeliveriesInRangeAsync(
        DateTime fromUtc, DateTime toUtc, Guid applicationId, CancellationToken ct = default);
}

public interface IClinicDocumentNumberCounterRepository
{
    /// <summary>
    /// The next sequence for (clinic, type, year), creating the counter row on first use. STAGED,
    /// not saved — it commits in the caller's own SaveChanges together with the document it numbers.
    /// </summary>
    Task<int> NextAsync(Guid applicationId, ClinicDocumentType documentType, int year, CancellationToken ct = default);
}
