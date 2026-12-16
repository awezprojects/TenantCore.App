using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TenantCore.Application.Features.IpdClinicalReports.Queries;
using TenantCore.Shared.Authorization;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Api.Controllers;

/// <summary>
/// ipd-clinical-flow D5: clinical registers. Deliberately NOT under "api/ipd-reports", which
/// BillingFeatureGuardMiddleware blocks (403) for clinics with billing turned off — these
/// registers are clinical, not financial. Each endpoint returns the complete set for the
/// requested range; the client slices it in memory (workspace rule 7).
/// </summary>
[ApiController]
[Route("api/ipd-clinical-reports")]
[Produces("application/json")]
[Authorize(Policy = AuthPolicies.RequireIpdCareTeam)]
public class IpdClinicalReportsController(ISender sender) : ClinicControllerBase
{
    [HttpGet("admissions")]
    [ProducesResponseType(typeof(IReadOnlyList<IpdAdmissionRegisterRowDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAdmissions(
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        [FromQuery] bool currentlyAdmitted,
        [FromQuery] Guid? patientId,
        CancellationToken ct)
        => Ok(await sender.Send(new GetIpdAdmissionRegisterQuery(
            GetApplicationId(), fromUtc, toUtc, currentlyAdmitted, patientId), ct));

    // One row per baby born in [fromUtc, toUtc). Feeds the Delivered patients list, Births by
    // gender and Deliveries by type — all grouped client-side from this single response.
    [HttpGet("deliveries")]
    [ProducesResponseType(typeof(IReadOnlyList<IpdDeliveryRegisterRowDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetDeliveries([FromQuery] DateTime fromUtc, [FromQuery] DateTime toUtc, CancellationToken ct)
        => Ok(await sender.Send(new GetIpdDeliveryRegisterQuery(GetApplicationId(), fromUtc, toUtc), ct));
}
