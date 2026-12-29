using MediatR;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdNotes.Common;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Application.Features.IpdNotes.Commands;

// Progress (clinical) notes — doctor-written. Log context: identifiers only (ADR-011).

public sealed record CreateIpdClinicalNoteCommand(
    Guid IpdRegistrationId, Guid ApplicationId, Guid UserId, SaveIpdClinicalNoteRequest Request)
    : IRequest<IpdClinicalNoteDto>, IBusinessAction, IActionLogContext
{
    public string ActionName => "IPD Progress Note Create";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; noteType=clinical";
}

public sealed record UpdateIpdClinicalNoteCommand(
    Guid IpdRegistrationId, Guid NoteId, Guid ApplicationId, Guid UserId, SaveIpdClinicalNoteRequest Request)
    : IRequest<IpdClinicalNoteDto>, IBusinessAction, IActionLogContext
{
    public string ActionName => "IPD Progress Note Update";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; noteType=clinical; noteId={NoteId}";
}

public sealed record DeleteIpdClinicalNoteCommand(
    Guid IpdRegistrationId, Guid NoteId, Guid ApplicationId, Guid UserId)
    : IRequest, IBusinessAction, IActionLogContext, IIpdEntryDeleteCommand
{
    public string ActionName => "IPD Progress Note Delete";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; noteType=clinical; noteId={NoteId}";
}
