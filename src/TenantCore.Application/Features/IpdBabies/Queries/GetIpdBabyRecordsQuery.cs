using MediatR;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Application.Features.IpdBabies.Queries;

public sealed record GetIpdBabyRecordsQuery(Guid IpdRegistrationId, Guid ApplicationId) : IRequest<IReadOnlyList<IpdBabyRecordDto>>;
