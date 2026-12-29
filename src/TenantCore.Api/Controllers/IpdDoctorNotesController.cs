using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TenantCore.Application.Features.IpdNotes.Commands;
using TenantCore.Application.Features.IpdNotes.Queries;
using TenantCore.Shared.Authorization;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Api.Controllers;

/// <summary>
/// ipd-clinical-flow: doctor-written IPD notes (progress notes in Phase 1b; PV, procedure and
/// lab notes follow in Phase 3a). Reads: whole IPD care team. Writes: clinical roles.
/// Deletes are soft (kept for medico-legal reasons, D6).
/// </summary>
[ApiController]
[Route("api/ipd-registrations/{ipdRegistrationId:guid}/notes")]
[Produces("application/json")]
[Authorize(Policy = AuthPolicies.RequireAuthenticated)]
public class IpdDoctorNotesController(ISender sender) : ClinicControllerBase
{
    [HttpGet("clinical")]
    [Authorize(Policy = AuthPolicies.RequireIpdCareTeam)]
    [ProducesResponseType(typeof(IReadOnlyList<IpdClinicalNoteDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetClinicalNotes(Guid ipdRegistrationId, [FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, CancellationToken ct)
        => Ok(await sender.Send(new GetIpdClinicalNotesQuery(ipdRegistrationId, GetApplicationId(), fromUtc, toUtc), ct));

    [HttpPost("clinical")]
    [Authorize(Policy = AuthPolicies.RequireClinical)]
    [ProducesResponseType(typeof(IpdClinicalNoteDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateClinicalNote(Guid ipdRegistrationId, [FromBody] SaveIpdClinicalNoteRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new CreateIpdClinicalNoteCommand(ipdRegistrationId, GetApplicationId(), GetCurrentUserId(), request), ct);
        return CreatedAtAction(nameof(GetClinicalNotes), new { ipdRegistrationId }, result);
    }

    [HttpPut("clinical/{noteId:guid}")]
    [Authorize(Policy = AuthPolicies.RequireClinical)]
    [ProducesResponseType(typeof(IpdClinicalNoteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateClinicalNote(Guid ipdRegistrationId, Guid noteId, [FromBody] SaveIpdClinicalNoteRequest request, CancellationToken ct)
        => Ok(await sender.Send(new UpdateIpdClinicalNoteCommand(ipdRegistrationId, noteId, GetApplicationId(), GetCurrentUserId(), request), ct));

    [HttpDelete("clinical/{noteId:guid}")]
    [Authorize(Policy = AuthPolicies.RequireClinical)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteClinicalNote(Guid ipdRegistrationId, Guid noteId, CancellationToken ct)
    {
        await sender.Send(new DeleteIpdClinicalNoteCommand(ipdRegistrationId, noteId, GetApplicationId(), GetCurrentUserId()), ct);
        return NoContent();
    }

    // ── PV examination (Phase 3a) ────────────────────────────────────────────

    [HttpGet("pv")]
    [Authorize(Policy = AuthPolicies.RequireIpdCareTeam)]
    [ProducesResponseType(typeof(IReadOnlyList<IpdPvExaminationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPvNotes(Guid ipdRegistrationId, [FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, CancellationToken ct)
        => Ok(await sender.Send(new GetIpdPvExaminationsQuery(ipdRegistrationId, GetApplicationId(), fromUtc, toUtc), ct));

    [HttpPost("pv")]
    [Authorize(Policy = AuthPolicies.RequireClinical)]
    [ProducesResponseType(typeof(IpdPvExaminationDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreatePvNote(Guid ipdRegistrationId, [FromBody] SaveIpdPvExaminationRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new CreateIpdPvExaminationCommand(ipdRegistrationId, GetApplicationId(), GetCurrentUserId(), request), ct);
        return CreatedAtAction(nameof(GetPvNotes), new { ipdRegistrationId }, result);
    }

    [HttpPut("pv/{noteId:guid}")]
    [Authorize(Policy = AuthPolicies.RequireClinical)]
    [ProducesResponseType(typeof(IpdPvExaminationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdatePvNote(Guid ipdRegistrationId, Guid noteId, [FromBody] SaveIpdPvExaminationRequest request, CancellationToken ct)
        => Ok(await sender.Send(new UpdateIpdPvExaminationCommand(ipdRegistrationId, noteId, GetApplicationId(), GetCurrentUserId(), request), ct));

    [HttpDelete("pv/{noteId:guid}")]
    [Authorize(Policy = AuthPolicies.RequireClinical)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletePvNote(Guid ipdRegistrationId, Guid noteId, CancellationToken ct)
    {
        await sender.Send(new DeleteIpdPvExaminationCommand(ipdRegistrationId, noteId, GetApplicationId(), GetCurrentUserId()), ct);
        return NoContent();
    }

    // ── Procedure record (Phase 3a) ──────────────────────────────────────────

    [HttpGet("procedure")]
    [Authorize(Policy = AuthPolicies.RequireIpdCareTeam)]
    [ProducesResponseType(typeof(IReadOnlyList<IpdProcedureRecordDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProcedures(Guid ipdRegistrationId, [FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, CancellationToken ct)
        => Ok(await sender.Send(new GetIpdProcedureRecordsQuery(ipdRegistrationId, GetApplicationId(), fromUtc, toUtc), ct));

    [HttpPost("procedure")]
    [Authorize(Policy = AuthPolicies.RequireClinical)]
    [ProducesResponseType(typeof(IpdProcedureRecordDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateProcedure(Guid ipdRegistrationId, [FromBody] SaveIpdProcedureRecordRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new CreateIpdProcedureRecordCommand(ipdRegistrationId, GetApplicationId(), GetCurrentUserId(), request), ct);
        return CreatedAtAction(nameof(GetProcedures), new { ipdRegistrationId }, result);
    }

    [HttpPut("procedure/{noteId:guid}")]
    [Authorize(Policy = AuthPolicies.RequireClinical)]
    [ProducesResponseType(typeof(IpdProcedureRecordDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateProcedure(Guid ipdRegistrationId, Guid noteId, [FromBody] SaveIpdProcedureRecordRequest request, CancellationToken ct)
        => Ok(await sender.Send(new UpdateIpdProcedureRecordCommand(ipdRegistrationId, noteId, GetApplicationId(), GetCurrentUserId(), request), ct));

    [HttpDelete("procedure/{noteId:guid}")]
    [Authorize(Policy = AuthPolicies.RequireClinical)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteProcedure(Guid ipdRegistrationId, Guid noteId, CancellationToken ct)
    {
        await sender.Send(new DeleteIpdProcedureRecordCommand(ipdRegistrationId, noteId, GetApplicationId(), GetCurrentUserId()), ct);
        return NoContent();
    }

    // ── Lab results — edited as sets (Phase 3a) ──────────────────────────────

    [HttpGet("lab")]
    [Authorize(Policy = AuthPolicies.RequireIpdCareTeam)]
    [ProducesResponseType(typeof(IReadOnlyList<IpdLabResultSetDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetLabResults(Guid ipdRegistrationId, [FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, CancellationToken ct)
        => Ok(await sender.Send(new GetIpdLabResultSetsQuery(ipdRegistrationId, GetApplicationId(), fromUtc, toUtc), ct));

    [HttpPost("lab")]
    [Authorize(Policy = AuthPolicies.RequireClinical)]
    [ProducesResponseType(typeof(IpdLabResultSetDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateLabResults(Guid ipdRegistrationId, [FromBody] SaveIpdLabResultSetRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new CreateIpdLabResultSetCommand(ipdRegistrationId, GetApplicationId(), GetCurrentUserId(), request), ct);
        return CreatedAtAction(nameof(GetLabResults), new { ipdRegistrationId }, result);
    }

    [HttpPut("lab/{resultSetId:guid}")]
    [Authorize(Policy = AuthPolicies.RequireClinical)]
    [ProducesResponseType(typeof(IpdLabResultSetDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ReplaceLabResults(Guid ipdRegistrationId, Guid resultSetId, [FromBody] SaveIpdLabResultSetRequest request, CancellationToken ct)
        => Ok(await sender.Send(new ReplaceIpdLabResultSetCommand(ipdRegistrationId, resultSetId, GetApplicationId(), GetCurrentUserId(), request), ct));

    [HttpDelete("lab/{resultSetId:guid}")]
    [Authorize(Policy = AuthPolicies.RequireClinical)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteLabResults(Guid ipdRegistrationId, Guid resultSetId, CancellationToken ct)
    {
        await sender.Send(new DeleteIpdLabResultSetCommand(ipdRegistrationId, resultSetId, GetApplicationId(), GetCurrentUserId()), ct);
        return NoContent();
    }
}
