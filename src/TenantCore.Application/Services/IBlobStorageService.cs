namespace TenantCore.Application.Services;

public interface IBlobStorageService
{
    /// <summary>Uploads a stream to the given blob path and returns the public URL.</summary>
    Task<string> UploadAsync(Stream stream, string blobPath, string contentType, CancellationToken ct = default);

    /// <summary>Deletes a blob by its path. No-op if it doesn't exist.</summary>
    Task DeleteAsync(string blobPath, CancellationToken ct = default);

    /// <summary>
    /// ipd-clinical-flow D9: opens a private blob for streaming back through an authenticated API
    /// endpoint (no SAS URL leaves the server). Null when the blob does not exist.
    /// </summary>
    Task<BlobDownload?> OpenReadAsync(string blobPath, CancellationToken ct = default);
}

/// <summary>An opened blob: the caller owns (and must dispose) <see cref="Content"/>.</summary>
public sealed record BlobDownload(Stream Content, string ContentType);
