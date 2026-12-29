using TenantCore.Domain.Common;
using TenantCore.Shared.Enums;

namespace TenantCore.Domain.Entities;

/// <summary>
/// One value inside one list section of an <see cref="IpdClinicalRecord"/>. Carries its own
/// ApplicationId (D12) — always copied from the parent record, never from a request.
/// </summary>
public class IpdClinicalRecordItem : BaseEntity
{
    public Guid ApplicationId { get; private set; }
    public Guid IpdClinicalRecordId { get; private set; }
    public HistoryItemType Section { get; private set; }
    public string Value { get; private set; } = string.Empty;
    public int SortOrder { get; private set; }

    private IpdClinicalRecordItem() { }

    internal static IpdClinicalRecordItem Create(
        Guid applicationId,
        Guid ipdClinicalRecordId,
        HistoryItemType section,
        string value,
        int sortOrder) => new()
    {
        Id = Guid.NewGuid(),
        ApplicationId = applicationId,
        IpdClinicalRecordId = ipdClinicalRecordId,
        Section = section,
        Value = value,
        SortOrder = sortOrder,
        CreatedAt = DateTime.UtcNow
    };
}
