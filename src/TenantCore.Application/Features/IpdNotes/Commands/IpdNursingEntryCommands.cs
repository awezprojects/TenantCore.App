using MediatR;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdNotes.Common;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Application.Features.IpdNotes.Commands;

// Nurse notes, temperature chart and monitoring chart — nursing roles. Log context: identifiers only.

public sealed record CreateIpdNursingNoteCommand(
    Guid IpdRegistrationId, Guid ApplicationId, Guid UserId, SaveIpdNursingNoteRequest Request)
    : IRequest<IpdNursingNoteDto>, IBusinessAction, IActionLogContext
{
    public string ActionName => "IPD Nurse Note Create";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; noteType=nursing";
}

public sealed record UpdateIpdNursingNoteCommand(
    Guid IpdRegistrationId, Guid NoteId, Guid ApplicationId, Guid UserId, SaveIpdNursingNoteRequest Request)
    : IRequest<IpdNursingNoteDto>, IBusinessAction, IActionLogContext
{
    public string ActionName => "IPD Nurse Note Update";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; noteType=nursing; noteId={NoteId}";
}

public sealed record DeleteIpdNursingNoteCommand(Guid IpdRegistrationId, Guid NoteId, Guid ApplicationId, Guid UserId)
    : IRequest, IBusinessAction, IActionLogContext, IIpdEntryDeleteCommand
{
    public string ActionName => "IPD Nurse Note Delete";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; noteType=nursing; noteId={NoteId}";
}

public sealed record CreateIpdTemperatureEntryCommand(
    Guid IpdRegistrationId, Guid ApplicationId, Guid UserId, SaveIpdTemperatureEntryRequest Request)
    : IRequest<IpdTemperatureEntryDto>, IBusinessAction, IActionLogContext
{
    public string ActionName => "IPD Temperature Entry Create";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; noteType=temperature";
}

public sealed record UpdateIpdTemperatureEntryCommand(
    Guid IpdRegistrationId, Guid NoteId, Guid ApplicationId, Guid UserId, SaveIpdTemperatureEntryRequest Request)
    : IRequest<IpdTemperatureEntryDto>, IBusinessAction, IActionLogContext
{
    public string ActionName => "IPD Temperature Entry Update";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; noteType=temperature; noteId={NoteId}";
}

public sealed record DeleteIpdTemperatureEntryCommand(Guid IpdRegistrationId, Guid NoteId, Guid ApplicationId, Guid UserId)
    : IRequest, IBusinessAction, IActionLogContext, IIpdEntryDeleteCommand
{
    public string ActionName => "IPD Temperature Entry Delete";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; noteType=temperature; noteId={NoteId}";
}

public sealed record CreateIpdMonitoringEntryCommand(
    Guid IpdRegistrationId, Guid ApplicationId, Guid UserId, SaveIpdMonitoringEntryRequest Request)
    : IRequest<IpdMonitoringEntryDto>, IBusinessAction, IActionLogContext
{
    public string ActionName => "IPD Monitoring Entry Create";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; noteType=monitoring";
}

public sealed record UpdateIpdMonitoringEntryCommand(
    Guid IpdRegistrationId, Guid NoteId, Guid ApplicationId, Guid UserId, SaveIpdMonitoringEntryRequest Request)
    : IRequest<IpdMonitoringEntryDto>, IBusinessAction, IActionLogContext
{
    public string ActionName => "IPD Monitoring Entry Update";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; noteType=monitoring; noteId={NoteId}";
}

public sealed record DeleteIpdMonitoringEntryCommand(Guid IpdRegistrationId, Guid NoteId, Guid ApplicationId, Guid UserId)
    : IRequest, IBusinessAction, IActionLogContext, IIpdEntryDeleteCommand
{
    public string ActionName => "IPD Monitoring Entry Delete";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; noteType=monitoring; noteId={NoteId}";
}
