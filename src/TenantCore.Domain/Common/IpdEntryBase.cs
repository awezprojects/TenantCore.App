namespace TenantCore.Domain.Common;

/// <summary>
/// ipd-clinical-flow D2: unmapped base for every repeatable, dated IPD entry (progress/PV/nursing
/// notes, vitals charts, drug chart, lab values, procedures, documents). EF maps each concrete
/// type to its own table — there is no inheritance mapping, this only shares the columns.
/// Deletes are soft (D6): the row is kept for medico-legal reasons and hidden everywhere.
/// </summary>
public abstract class IpdEntryBase : AuditableEntity
{
    public Guid ApplicationId { get; protected set; }
    public Guid IpdRegistrationId { get; protected set; }

    /// <summary>The clinical date-time of the entry (UTC) — entered by the user, defaults to now.</summary>
    public DateTime RecordedAt { get; protected set; }

    /// <summary>The signed-in author (from the JWT, never a request body).</summary>
    public Guid RecordedByUserId { get; protected set; }

    /// <summary>Author's display name, snapshotted at write time (D13).</summary>
    public string RecordedByName { get; protected set; } = string.Empty;

    public bool IsDeleted { get; protected set; }
    public DateTime? DeletedAt { get; protected set; }
    public Guid? DeletedByUserId { get; protected set; }

    protected void InitializeEntry(
        Guid applicationId, Guid ipdRegistrationId, DateTime recordedAtUtc, Guid recordedByUserId, string recordedByName)
    {
        Id = Guid.NewGuid();
        ApplicationId = applicationId;
        IpdRegistrationId = ipdRegistrationId;
        RecordedAt = recordedAtUtc;
        RecordedByUserId = recordedByUserId;
        RecordedByName = recordedByName;
        CreatedAt = DateTime.UtcNow;
        SetCreatedBy(recordedByUserId.ToString());
    }

    /// <summary>Call at the start of every mutation of a concrete entry.</summary>
    protected void BeginEdit(DateTime recordedAtUtc, Guid editedByUserId)
    {
        if (IsDeleted)
            throw new InvalidOperationException("This entry was deleted and can no longer be edited.");

        RecordedAt = recordedAtUtc;
        SetUpdatedBy(editedByUserId.ToString());
    }

    public void MarkDeleted(Guid deletedByUserId)
    {
        if (IsDeleted) return;

        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
        DeletedByUserId = deletedByUserId;
        SetUpdatedBy(deletedByUserId.ToString());
    }
}
