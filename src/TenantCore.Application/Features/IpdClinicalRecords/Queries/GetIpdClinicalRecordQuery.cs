using MediatR;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Application.Features.IpdClinicalRecords.Queries;

public sealed record GetIpdClinicalRecordQuery(Guid IpdRegistrationId, Guid ApplicationId) : IRequest<IpdClinicalRecordDto>;
