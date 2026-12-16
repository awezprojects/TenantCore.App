using TenantCore.Domain.Common;

namespace TenantCore.Domain.Entities;

/// <summary>
/// Append-only correction to a finalized <see cref="IpdClinicalRecord"/> (D6). Never edited
/// or deleted. Printed after "Advice on discharge" on the discharge card.
/// </summary>
public class IpdClinicalRecordAddendum : BaseEntity
{
    public Guid ApplicationId { get; private set; }
    public Guid IpdClinicalRecordId { get; private set; }
    public string Text { get; private set; } = string.Empty;
    public DateTime AddedAt { get; private set; }
    public Guid AddedByUserId { get; private set; }
    public string AddedByName { get; private set; } = string.Empty;

    private IpdClinicalRecordAddendum() { }

    internal static IpdClinicalRecordAddendum Create(
        Guid applicationId,
        Guid ipdClinicalRecordId,
        string text,
        Guid addedByUserId,
        string addedByName) => new()
    {
        Id = Guid.NewGuid(),
        ApplicationId = applicationId,
        IpdClinicalRecordId = ipdClinicalRecordId,
        Text = text,
        AddedAt = DateTime.UtcNow,
        AddedByUserId = addedByUserId,
        AddedByName = addedByName,
        CreatedAt = DateTime.UtcNow
    };
}
