using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TenantCore.Application.Features.IpdDocuments;
using TenantCore.Shared.Authorization;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Api.Controllers;

/// <summary>
/// ipd-clinical-flow (spec §3, D9): files attached to an admission. Upload/list: IPD care team;
/// delete (soft): clinical roles. Downloads are streamed only through this authenticated,
/// clinic-checked endpoint — no storage URL is ever handed to the browser. All validation
/// (type, size, signature) lives in the command's validator/handler, not here.
/// </summary>
[ApiController]
[Route("api/ipd-registrations/{ipdRegistrationId:guid}/documents")]
[Produces("application/json")]
[Authorize(Policy = AuthPolicies.RequireAuthenticated)]
public class IpdDocumentsController(ISender sender) : ClinicControllerBase
{
    private const long MaxRequestBytes = 10 * 1024 * 1024 + 64 * 1024;   // 10 MB file + form overhead

    [HttpGet]
    [Authorize(Policy = AuthPolicies.RequireIpdCareTeam)]
    [ProducesResponseType(typeof(IReadOnlyList<IpdDocumentDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(Guid ipdRegistrationId, CancellationToken ct)
        => Ok(await sender.Send(new GetIpdDocumentsQuery(ipdRegistrationId, GetApplicationId()), ct));

    [HttpPost]
    [Authorize(Policy = AuthPolicies.RequireIpdCareTeam)]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    [ProducesResponseType(typeof(IpdDocumentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Upload(
        Guid ipdRegistrationId,
        IFormFile? file,
        [FromForm] string? displayName,
        [FromForm] DateTime? recordedAt,
        CancellationToken ct)
    {
        await using var stream = file?.OpenReadStream() ?? Stream.Null;
        var result = await sender.Send(new UploadIpdDocumentCommand(
            ipdRegistrationId, GetApplicationId(), GetCurrentUserId(), stream,
            file?.FileName ?? string.Empty, file?.ContentType ?? string.Empty, file?.Length ?? 0,
            displayName ?? string.Empty, recordedAt ?? DateTime.UtcNow), ct);
        return CreatedAtAction(nameof(GetAll), new { ipdRegistrationId }, result);
    }

    [HttpGet("{documentId:guid}/content")]
    [Authorize(Policy = AuthPolicies.RequireIpdCareTeam)]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(Guid ipdRegistrationId, Guid documentId, CancellationToken ct)
    {
        var content = await sender.Send(new GetIpdDocumentContentQuery(ipdRegistrationId, documentId, GetApplicationId()), ct);
        // OBS-IPDC-04: user-uploaded content — the browser must trust the declared PDF/JPG/PNG type
        // and never sniff it into something it can run.
        Response.Headers.XContentTypeOptions = "nosniff";
        // FileStreamResult disposes the blob stream once the response is written.
        return File(content.Content, content.ContentType, content.DownloadFileName);
    }

    [HttpDelete("{documentId:guid}")]
    [Authorize(Policy = AuthPolicies.RequireClinical)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid ipdRegistrationId, Guid documentId, CancellationToken ct)
    {
        await sender.Send(new DeleteIpdDocumentCommand(ipdRegistrationId, documentId, GetApplicationId(), GetCurrentUserId()), ct);
        return NoContent();
    }
}
