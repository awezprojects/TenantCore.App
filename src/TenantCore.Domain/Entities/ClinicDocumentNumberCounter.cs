using TenantCore.Domain.Common;
using TenantCore.Shared.Enums;

namespace TenantCore.Domain.Entities;

/// <summary>
/// ipd-clinical-flow D7: per-clinic, per-year, per-document-type sequence (first use: birth
/// certificates). Like <see cref="OpdRegistrationNumberCounter"/> it is never decremented, so a
/// number is never reused — not even after the document it was issued for is voided.
/// </summary>
public class ClinicDocumentNumberCounter : BaseEntity
{
    public Guid ApplicationId { get; private set; }
    public ClinicDocumentType DocumentType { get; private set; }
    public int Year { get; private set; }
    public int LastSequence { get; private set; }

    private ClinicDocumentNumberCounter() { }

    public static ClinicDocumentNumberCounter Create(Guid applicationId, ClinicDocumentType documentType, int year) => new()
    {
        Id = Guid.NewGuid(),
        ApplicationId = applicationId,
        DocumentType = documentType,
        Year = year,
        LastSequence = 0,
        CreatedAt = DateTime.UtcNow
    };

    public int Next()
    {
        LastSequence++;
        SetUpdatedAt();
        return LastSequence;
    }
}
