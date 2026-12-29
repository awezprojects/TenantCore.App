using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TenantCore.Application.Features.IpdClinicalRecords.Commands;
using TenantCore.Application.Features.IpdClinicalRecords.Queries;
using TenantCore.Shared.Authorization;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Shared.Enums;

namespace TenantCore.Api.Controllers;

/// <summary>
/// ipd-clinical-flow: the doctor's clinical record for one admission, its addenda and the
/// discharge-card data. Reads: whole IPD care team (incl. nurses, reception). Writes: clinical
/// roles only. Business rules live in the handlers (edit window: IIpdClinicalWriteGuard).
/// </summary>
[ApiController]
[Route("api/ipd-registrations/{ipdRegistrationId:guid}")]
[Produces("application/json")]
[Authorize(Policy = AuthPolicies.RequireAuthenticated)]
public class IpdClinicalRecordController(ISender sender) : ClinicControllerBase
{
    [HttpGet("clinical-record")]
    [Authorize(Policy = AuthPolicies.RequireIpdCareTeam)]
    [ProducesResponseType(typeof(IpdClinicalRecordDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid ipdRegistrationId, CancellationToken ct)
        => Ok(await sender.Send(new GetIpdClinicalRecordQuery(ipdRegistrationId, GetApplicationId()), ct));

    [HttpPut("clinical-record")]
    [Authorize(Policy = AuthPolicies.RequireClinical)]
    [ProducesResponseType(typeof(IpdClinicalRecordDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Save(Guid ipdRegistrationId, [FromBody] SaveIpdClinicalRecordRequest request, CancellationToken ct)
        => Ok(await sender.Send(new SaveIpdClinicalRecordCommand(
            ipdRegistrationId, GetApplicationId(), GetCurrentUserId(), request), ct));

    [HttpPost("clinical-record/finalize")]
    [Authorize(Policy = AuthPolicies.RequireClinical)]
    [ProducesResponseType(typeof(IpdClinicalRecordDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Finalize(Guid ipdRegistrationId, [FromBody] FinalizeIpdClinicalRecordRequest request, CancellationToken ct)
        => Ok(await sender.Send(new FinalizeIpdClinicalRecordCommand(
            ipdRegistrationId, GetApplicationId(), GetCurrentUserId(), request.RowVersion ?? string.Empty), ct));

    [HttpPost("clinical-record/addenda")]
    [Authorize(Policy = AuthPolicies.RequireClinical)]
    [ProducesResponseType(typeof(IpdClinicalRecordAddendumDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddAddendum(Guid ipdRegistrationId, [FromBody] AddIpdClinicalRecordAddendumRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new AddIpdClinicalRecordAddendumCommand(
            ipdRegistrationId, GetApplicationId(), GetCurrentUserId(), request.Text), ct);
        return CreatedAtAction(nameof(Get), new { ipdRegistrationId }, result);
    }

    [HttpGet("discharge-card")]
    [Authorize(Policy = AuthPolicies.RequireIpdCareTeam)]
    [ProducesResponseType(typeof(IpdDischargeCardDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDischargeCard(Guid ipdRegistrationId, [FromQuery] DischargeCardType? type, CancellationToken ct)
        => Ok(await sender.Send(new GetIpdDischargeCardQuery(ipdRegistrationId, GetApplicationId(), type), ct));

    // spec §4/§9.4: the discharge pack — chosen sections within an optional date range, one call.
    [HttpGet("discharge-pack")]
    [Authorize(Policy = AuthPolicies.RequireIpdCareTeam)]
    [ProducesResponseType(typeof(IpdDischargePackDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDischargePack(
        Guid ipdRegistrationId, [FromQuery] int sections, [FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, CancellationToken ct)
        // OBS-IPDC-06: bound as a number so an unknown bit (e.g. 512) reaches the query validator and
        // gets "Choose at least one valid section to print." instead of the binder's "The value '512' is invalid."
        => Ok(await sender.Send(new GetIpdDischargePackQuery(ipdRegistrationId, GetApplicationId(), (DischargePackSections)sections, fromUtc, toUtc), ct));
}
