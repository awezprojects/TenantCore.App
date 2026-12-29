using TenantCore.Domain.Entities;
using TenantCore.Shared.Enums;

namespace TenantCore.Domain.Interfaces;

public interface IHistoryLookupItemRepository : IRepository<HistoryLookupItem>
{
    // Global (ApplicationId == null) items plus this clinic's own custom additions.
    Task<List<HistoryLookupItem>> GetForApplicationAsync(Guid applicationId, CancellationToken ct = default);

    Task<HistoryLookupItem?> FindAsync(HistoryItemType type, Guid applicationId, string value, CancellationToken ct = default);

    // ipd-clinical-flow D8: only a row this clinic added itself (ApplicationId == applicationId).
    // A global default (ApplicationId == null) or another clinic's row returns null → 404.
    Task<HistoryLookupItem?> GetClinicOwnedAsync(Guid id, Guid applicationId, CancellationToken ct = default);
}
