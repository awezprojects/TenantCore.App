using MediatR;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Shared.Enums;

namespace TenantCore.Application.Features.IpdClinicalRecords.Queries;

// spec §4 "all reports" print / §9.4 discharge pack: the selected sections, within an optional
// [FromUtc, ToUtc) window, in ONE response (rule 7).
public sealed record GetIpdDischargePackQuery(
    Guid IpdRegistrationId,
    Guid ApplicationId,
    DischargePackSections Sections,
    DateTime? FromUtc,
    DateTime? ToUtc) : IRequest<IpdDischargePackDto>;
