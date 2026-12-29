using MediatR;
using TenantCore.Application.Common;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Application.Features.IpdClinicalRecords.Commands;

public sealed record AddIpdClinicalRecordAddendumCommand(
    Guid IpdRegistrationId,
    Guid ApplicationId,
    Guid UserId,
    string Text) : IRequest<IpdClinicalRecordAddendumDto>, IBusinessAction, IActionLogContext
{
    public string ActionName => "IPD Clinical Record Addendum";

    // The addendum text is clinical content — never logged.
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}";
}
