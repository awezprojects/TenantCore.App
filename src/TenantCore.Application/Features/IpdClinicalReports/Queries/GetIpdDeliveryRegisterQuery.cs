using MediatR;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Application.Features.IpdClinicalReports.Queries;

// ONE fetch feeds the Delivered patients list, Births by gender and Deliveries by type (D5, rule 7).
public sealed record GetIpdDeliveryRegisterQuery(Guid ApplicationId, DateTime FromUtc, DateTime ToUtc)
    : IRequest<IReadOnlyList<IpdDeliveryRegisterRowDto>>;
