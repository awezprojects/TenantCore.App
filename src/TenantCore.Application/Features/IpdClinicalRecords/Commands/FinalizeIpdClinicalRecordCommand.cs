using MediatR;
using TenantCore.Application.Common;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Application.Features.IpdClinicalRecords.Commands;

public sealed record FinalizeIpdClinicalRecordCommand(
    Guid IpdRegistrationId,
    Guid ApplicationId,
    Guid UserId,
    string RowVersion) : IRequest<IpdClinicalRecordDto>, IBusinessAction, IActionLogContext
{
    public string ActionName => "IPD Clinical Record Finalize";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}";
}
