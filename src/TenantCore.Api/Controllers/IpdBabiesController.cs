using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TenantCore.Application.Features.IpdBabies.Commands;
using TenantCore.Application.Features.IpdBabies.Queries;
using TenantCore.Shared.Authorization;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Api.Controllers;

/// <summary>
/// ipd-clinical-flow (spec §5–§6): baby records of a delivery admission and their clinic birth
/// certificates. Reads: IPD care team. Writes: clinical roles. Certificate issue (= first print):
/// clinic staff incl. reception. Void: Clinic Admin only (D7). Deletes are soft (D6).
/// </summary>
[ApiController]
[Route("api/ipd-registrations/{ipdRegistrationId:guid}/babies")]
[Produces("application/json")]
[Authorize(Policy = AuthPolicies.RequireAuthenticated)]
public class IpdBabiesController(ISender sender) : ClinicControllerBase
{
    [HttpGet]
    [Authorize(Policy = AuthPolicies.RequireIpdCareTeam)]
    [ProducesResponseType(typeof(IReadOnlyList<IpdBabyRecordDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(Guid ipdRegistrationId, CancellationToken ct)
        => Ok(await sender.Send(new GetIpdBabyRecordsQuery(ipdRegistrationId, GetApplicationId()), ct));

    [HttpPost]
    [Authorize(Policy = AuthPolicies.RequireClinical)]
    [ProducesResponseType(typeof(IpdBabyRecordDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(Guid ipdRegistrationId, [FromBody] CreateIpdBabyRecordRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new CreateIpdBabyRecordCommand(ipdRegistrationId, GetApplicationId(), GetCurrentUserId(), request), ct);
        return CreatedAtAction(nameof(GetAll), new { ipdRegistrationId }, result);
    }

    [HttpPut("{babyId:guid}")]
    [Authorize(Policy = AuthPolicies.RequireClinical)]
    [ProducesResponseType(typeof(IpdBabyRecordDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid ipdRegistrationId, Guid babyId, [FromBody] UpdateIpdBabyRecordRequest request, CancellationToken ct)
        => Ok(await sender.Send(new UpdateIpdBabyRecordCommand(ipdRegistrationId, babyId, GetApplicationId(), GetCurrentUserId(), request), ct));

    [HttpDelete("{babyId:guid}")]
    [Authorize(Policy = AuthPolicies.RequireClinical)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid ipdRegistrationId, Guid babyId, CancellationToken ct)
    {
        await sender.Send(new DeleteIpdBabyRecordCommand(ipdRegistrationId, babyId, GetApplicationId(), GetCurrentUserId()), ct);
        return NoContent();
    }

    // POST, not GET: the first call issues (and permanently consumes) a certificate number.
    // Idempotent afterwards — the same certificate comes back.
    [HttpPost("{babyId:guid}/certificate")]
    [Authorize(Policy = AuthPolicies.RequireClinicStaff)]
    [ProducesResponseType(typeof(BirthCertificateDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> IssueCertificate(Guid ipdRegistrationId, Guid babyId, CancellationToken ct)
        => Ok(await sender.Send(new IssueBirthCertificateCommand(ipdRegistrationId, babyId, GetApplicationId(), GetCurrentUserId()), ct));

    [HttpPost("{babyId:guid}/certificate/void")]
    [Authorize(Policy = AuthPolicies.RequireClinicAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> VoidCertificate(Guid ipdRegistrationId, Guid babyId, [FromBody] VoidBirthCertificateRequest request, CancellationToken ct)
    {
        await sender.Send(new VoidBirthCertificateCommand(ipdRegistrationId, babyId, GetApplicationId(), GetCurrentUserId(), request.Reason), ct);
        return NoContent();
    }
}
