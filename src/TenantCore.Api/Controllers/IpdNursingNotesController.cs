using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TenantCore.Application.Features.IpdNotes.Commands;
using TenantCore.Application.Features.IpdNotes.Queries;
using TenantCore.Shared.Authorization;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Api.Controllers;

/// <summary>
/// ipd-clinical-flow D4: nurse-written IPD entries — nurse notes, temperature chart, monitoring
/// chart (drug chart follows in Phase 3a). Reads: whole IPD care team. Writes: RequireNursing
/// (Nurse, Doctor, Clinic Admin, Clinic Manager). Deletes are soft (D6).
/// </summary>
[ApiController]
[Route("api/ipd-registrations/{ipdRegistrationId:guid}/notes")]
[Produces("application/json")]
[Authorize(Policy = AuthPolicies.RequireAuthenticated)]
public class IpdNursingNotesController(ISender sender) : ClinicControllerBase
{
    // ── Nurse notes ──────────────────────────────────────────────────────────

    [HttpGet("nursing")]
    [Authorize(Policy = AuthPolicies.RequireIpdCareTeam)]
    [ProducesResponseType(typeof(IReadOnlyList<IpdNursingNoteDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNursingNotes(Guid ipdRegistrationId, [FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, CancellationToken ct)
        => Ok(await sender.Send(new GetIpdNursingNotesQuery(ipdRegistrationId, GetApplicationId(), fromUtc, toUtc), ct));

    [HttpPost("nursing")]
    [Authorize(Policy = AuthPolicies.RequireNursing)]
    [ProducesResponseType(typeof(IpdNursingNoteDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateNursingNote(Guid ipdRegistrationId, [FromBody] SaveIpdNursingNoteRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new CreateIpdNursingNoteCommand(ipdRegistrationId, GetApplicationId(), GetCurrentUserId(), request), ct);
        return CreatedAtAction(nameof(GetNursingNotes), new { ipdRegistrationId }, result);
    }

    [HttpPut("nursing/{noteId:guid}")]
    [Authorize(Policy = AuthPolicies.RequireNursing)]
    [ProducesResponseType(typeof(IpdNursingNoteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateNursingNote(Guid ipdRegistrationId, Guid noteId, [FromBody] SaveIpdNursingNoteRequest request, CancellationToken ct)
        => Ok(await sender.Send(new UpdateIpdNursingNoteCommand(ipdRegistrationId, noteId, GetApplicationId(), GetCurrentUserId(), request), ct));

    [HttpDelete("nursing/{noteId:guid}")]
    [Authorize(Policy = AuthPolicies.RequireNursing)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteNursingNote(Guid ipdRegistrationId, Guid noteId, CancellationToken ct)
    {
        await sender.Send(new DeleteIpdNursingNoteCommand(ipdRegistrationId, noteId, GetApplicationId(), GetCurrentUserId()), ct);
        return NoContent();
    }

    // ── Temperature chart ────────────────────────────────────────────────────

    [HttpGet("temperature")]
    [Authorize(Policy = AuthPolicies.RequireIpdCareTeam)]
    [ProducesResponseType(typeof(IReadOnlyList<IpdTemperatureEntryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTemperatureEntries(Guid ipdRegistrationId, [FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, CancellationToken ct)
        => Ok(await sender.Send(new GetIpdTemperatureEntriesQuery(ipdRegistrationId, GetApplicationId(), fromUtc, toUtc), ct));

    [HttpPost("temperature")]
    [Authorize(Policy = AuthPolicies.RequireNursing)]
    [ProducesResponseType(typeof(IpdTemperatureEntryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateTemperatureEntry(Guid ipdRegistrationId, [FromBody] SaveIpdTemperatureEntryRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new CreateIpdTemperatureEntryCommand(ipdRegistrationId, GetApplicationId(), GetCurrentUserId(), request), ct);
        return CreatedAtAction(nameof(GetTemperatureEntries), new { ipdRegistrationId }, result);
    }

    [HttpPut("temperature/{noteId:guid}")]
    [Authorize(Policy = AuthPolicies.RequireNursing)]
    [ProducesResponseType(typeof(IpdTemperatureEntryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateTemperatureEntry(Guid ipdRegistrationId, Guid noteId, [FromBody] SaveIpdTemperatureEntryRequest request, CancellationToken ct)
        => Ok(await sender.Send(new UpdateIpdTemperatureEntryCommand(ipdRegistrationId, noteId, GetApplicationId(), GetCurrentUserId(), request), ct));

    [HttpDelete("temperature/{noteId:guid}")]
    [Authorize(Policy = AuthPolicies.RequireNursing)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteTemperatureEntry(Guid ipdRegistrationId, Guid noteId, CancellationToken ct)
    {
        await sender.Send(new DeleteIpdTemperatureEntryCommand(ipdRegistrationId, noteId, GetApplicationId(), GetCurrentUserId()), ct);
        return NoContent();
    }

    // ── Monitoring chart ─────────────────────────────────────────────────────

    [HttpGet("monitoring")]
    [Authorize(Policy = AuthPolicies.RequireIpdCareTeam)]
    [ProducesResponseType(typeof(IReadOnlyList<IpdMonitoringEntryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMonitoringEntries(Guid ipdRegistrationId, [FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, CancellationToken ct)
        => Ok(await sender.Send(new GetIpdMonitoringEntriesQuery(ipdRegistrationId, GetApplicationId(), fromUtc, toUtc), ct));

    [HttpPost("monitoring")]
    [Authorize(Policy = AuthPolicies.RequireNursing)]
    [ProducesResponseType(typeof(IpdMonitoringEntryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateMonitoringEntry(Guid ipdRegistrationId, [FromBody] SaveIpdMonitoringEntryRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new CreateIpdMonitoringEntryCommand(ipdRegistrationId, GetApplicationId(), GetCurrentUserId(), request), ct);
        return CreatedAtAction(nameof(GetMonitoringEntries), new { ipdRegistrationId }, result);
    }

    [HttpPut("monitoring/{noteId:guid}")]
    [Authorize(Policy = AuthPolicies.RequireNursing)]
    [ProducesResponseType(typeof(IpdMonitoringEntryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateMonitoringEntry(Guid ipdRegistrationId, Guid noteId, [FromBody] SaveIpdMonitoringEntryRequest request, CancellationToken ct)
        => Ok(await sender.Send(new UpdateIpdMonitoringEntryCommand(ipdRegistrationId, noteId, GetApplicationId(), GetCurrentUserId(), request), ct));

    [HttpDelete("monitoring/{noteId:guid}")]
    [Authorize(Policy = AuthPolicies.RequireNursing)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteMonitoringEntry(Guid ipdRegistrationId, Guid noteId, CancellationToken ct)
    {
        await sender.Send(new DeleteIpdMonitoringEntryCommand(ipdRegistrationId, noteId, GetApplicationId(), GetCurrentUserId()), ct);
        return NoContent();
    }

    // ── Drug chart (Phase 3a) ────────────────────────────────────────────────

    [HttpGet("medication")]
    [Authorize(Policy = AuthPolicies.RequireIpdCareTeam)]
    [ProducesResponseType(typeof(IReadOnlyList<IpdMedicationChartEntryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMedicationEntries(Guid ipdRegistrationId, [FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, CancellationToken ct)
        => Ok(await sender.Send(new GetIpdMedicationChartEntriesQuery(ipdRegistrationId, GetApplicationId(), fromUtc, toUtc), ct));

    [HttpPost("medication")]
    [Authorize(Policy = AuthPolicies.RequireNursing)]
    [ProducesResponseType(typeof(IpdMedicationChartEntryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateMedicationEntry(Guid ipdRegistrationId, [FromBody] SaveIpdMedicationChartEntryRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new CreateIpdMedicationChartEntryCommand(ipdRegistrationId, GetApplicationId(), GetCurrentUserId(), request), ct);
        return CreatedAtAction(nameof(GetMedicationEntries), new { ipdRegistrationId }, result);
    }

    [HttpPut("medication/{noteId:guid}")]
    [Authorize(Policy = AuthPolicies.RequireNursing)]
    [ProducesResponseType(typeof(IpdMedicationChartEntryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateMedicationEntry(Guid ipdRegistrationId, Guid noteId, [FromBody] SaveIpdMedicationChartEntryRequest request, CancellationToken ct)
        => Ok(await sender.Send(new UpdateIpdMedicationChartEntryCommand(ipdRegistrationId, noteId, GetApplicationId(), GetCurrentUserId(), request), ct));

    [HttpDelete("medication/{noteId:guid}")]
    [Authorize(Policy = AuthPolicies.RequireNursing)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteMedicationEntry(Guid ipdRegistrationId, Guid noteId, CancellationToken ct)
    {
        await sender.Send(new DeleteIpdMedicationChartEntryCommand(ipdRegistrationId, noteId, GetApplicationId(), GetCurrentUserId()), ct);
        return NoContent();
    }
}
