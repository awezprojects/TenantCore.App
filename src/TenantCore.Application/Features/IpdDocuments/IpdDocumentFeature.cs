using MediatR;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdNotes.Common;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Application.Features.IpdDocuments;

// ipd-clinical-flow Phase 3b (spec §3 "Documents", D9).

/// <summary>D9: what may be uploaded — PDF, JPG, PNG up to 10 MB, verified by file signature.</summary>
public static class IpdDocumentFileRules
{
    public static readonly IReadOnlyDictionary<string, string> AllowedTypesByExtension = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png"
    };

    public const int FileNameMaxLength = 255;
    public const int DisplayNameMaxLength = 150;

    public static string? ExtensionOf(string? fileName) =>
        string.IsNullOrWhiteSpace(fileName) ? null : Path.GetExtension(fileName).ToLowerInvariant();

    public static bool IsAllowed(string? fileName, string? contentType)
    {
        var ext = ExtensionOf(fileName);
        return ext is not null &&
               AllowedTypesByExtension.TryGetValue(ext, out var expected) &&
               string.Equals(expected, contentType, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Checks the file's first bytes really are a PDF / JPEG / PNG (a renamed .exe is refused).</summary>
    public static bool HasMatchingSignature(ReadOnlySpan<byte> head, string contentType) => contentType.ToLowerInvariant() switch
    {
        "application/pdf" => head.Length >= 4 && head[0] == 0x25 && head[1] == 0x50 && head[2] == 0x44 && head[3] == 0x46,       // %PDF
        "image/png" => head.Length >= 8 && head[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
        "image/jpeg" => head.Length >= 3 && head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF,
        _ => false
    };
}

/// <summary>Upload. The file name is never logged (it often contains the patient's name).</summary>
public sealed record UploadIpdDocumentCommand(
    Guid IpdRegistrationId,
    Guid ApplicationId,
    Guid UserId,
    Stream Content,
    string FileName,
    string ContentType,
    long SizeBytes,
    string DisplayName,
    DateTime RecordedAt) : IRequest<IpdDocumentDto>, IBusinessAction, IActionLogContext
{
    public string ActionName => "IPD Document Upload";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; sizeBytes={SizeBytes}; contentType={ContentType}";
}

public sealed record DeleteIpdDocumentCommand(Guid IpdRegistrationId, Guid NoteId, Guid ApplicationId, Guid UserId)
    : IRequest, IBusinessAction, IActionLogContext, IIpdEntryDeleteCommand
{
    public string ActionName => "IPD Document Delete";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; documentId={NoteId}";
}

public sealed record GetIpdDocumentsQuery(Guid IpdRegistrationId, Guid ApplicationId, DateTime? FromUtc = null, DateTime? ToUtc = null)
    : IRequest<IReadOnlyList<IpdDocumentDto>>, IIpdEntryListQuery;

public sealed record GetIpdDocumentContentQuery(Guid IpdRegistrationId, Guid DocumentId, Guid ApplicationId) : IRequest<IpdDocumentContent>;

/// <summary>Stream + headers for the download response. The API layer disposes the stream.</summary>
public sealed record IpdDocumentContent(Stream Content, string ContentType, string DownloadFileName);
