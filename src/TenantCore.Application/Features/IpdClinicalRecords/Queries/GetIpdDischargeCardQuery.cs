using MediatR;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Shared.Enums;

namespace TenantCore.Application.Features.IpdClinicalRecords.Queries;

// CardType null → the default for the admission (Normal in Phase 1a; Delivery once the
// admission has a baby record, Phase 2).
public sealed record GetIpdDischargeCardQuery(
    Guid IpdRegistrationId,
    Guid ApplicationId,
    DischargeCardType? CardType) : IRequest<IpdDischargeCardDto>;
