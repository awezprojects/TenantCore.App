using TenantCore.Domain.Common;

namespace TenantCore.Domain.Entities;

/// <summary>
/// ipd-clinical-flow (spec §3, D9): a file attached to an admission (scanned report, consent…).
/// Only the private blob PATH is stored — never a SAS/public URL; downloads stream through an
/// authenticated, clinic-checked API endpoint. A soft delete keeps the blob.
/// </summary>
public class IpdDocument : IpdEntryBase
{
    public const long MaxSizeBytes = 10 * 1024 * 1024;

    public string DisplayName { get; private set; } = string.Empty;
    public string OriginalFileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long SizeBytes { get; private set; }
    public string BlobPath { get; private set; } = string.Empty;

    private IpdDocument() { }

    /// <summary>Creates the row with a caller-chosen id so the blob path can embed it before the upload.</summary>
    public static IpdDocument Create(
        Guid id, Guid applicationId, Guid ipdRegistrationId, DateTime recordedAtUtc, Guid userId, string userName,
        string displayName, string originalFileName, string contentType, long sizeBytes, string blobPath)
    {
        var document = new IpdDocument();
        document.InitializeEntry(applicationId, ipdRegistrationId, recordedAtUtc, userId, userName);
        document.Id = id;
        document.DisplayName = displayName.Trim();
        document.OriginalFileName = originalFileName;
        document.ContentType = contentType;
        document.SizeBytes = sizeBytes;
        document.BlobPath = blobPath;
        return document;
    }

    /// <summary>The blob path layout (D9): clinic → admission → document id + extension.</summary>
    public static string BuildBlobPath(Guid applicationId, Guid ipdRegistrationId, Guid documentId, string extension) =>
        $"ipd/{applicationId}/{ipdRegistrationId}/{documentId}{extension.ToLowerInvariant()}";
}
