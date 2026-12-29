using MediatR;
using TenantCore.Application.Common;

namespace TenantCore.Application.Features.HistoryLookupItems.Commands;

// ipd-clinical-flow D8: a clinic may delete only the master-list values it added itself.
// Records that already used the value keep their text (items store the string, not an id).
public sealed record DeleteHistoryLookupItemCommand(Guid Id, Guid ApplicationId) : IRequest, IBusinessAction, IActionLogContext
{
    public string ActionName => "Master List Item Delete";
    public string? ActionLogContext => $"lookupItemId={Id}";
}
