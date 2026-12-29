using MediatR;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdNotes.Common;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Application.Features.IpdNotes.Commands;

// Phase 3a (spec §3). PV, procedure and lab entries are doctor-written; the drug chart is
// nursing. Log context: identifiers only — never drug names, values or findings (ADR-011).

// ── PV examination ─────────────────────────────────────────────────────────────

public sealed record CreateIpdPvExaminationCommand(Guid IpdRegistrationId, Guid ApplicationId, Guid UserId, SaveIpdPvExaminationRequest Request)
    : IRequest<IpdPvExaminationDto>, IBusinessAction, IActionLogContext
{
    public string ActionName => "IPD PV Note Create";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; noteType=pv";
}

public sealed record UpdateIpdPvExaminationCommand(Guid IpdRegistrationId, Guid NoteId, Guid ApplicationId, Guid UserId, SaveIpdPvExaminationRequest Request)
    : IRequest<IpdPvExaminationDto>, IBusinessAction, IActionLogContext
{
    public string ActionName => "IPD PV Note Update";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; noteType=pv; noteId={NoteId}";
}

public sealed record DeleteIpdPvExaminationCommand(Guid IpdRegistrationId, Guid NoteId, Guid ApplicationId, Guid UserId)
    : IRequest, IBusinessAction, IActionLogContext, IIpdEntryDeleteCommand
{
    public string ActionName => "IPD PV Note Delete";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; noteType=pv; noteId={NoteId}";
}

// ── Drug chart ─────────────────────────────────────────────────────────────────

public sealed record CreateIpdMedicationChartEntryCommand(Guid IpdRegistrationId, Guid ApplicationId, Guid UserId, SaveIpdMedicationChartEntryRequest Request)
    : IRequest<IpdMedicationChartEntryDto>, IBusinessAction, IActionLogContext
{
    public string ActionName => "IPD Drug Chart Entry Create";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; noteType=medication";
}

public sealed record UpdateIpdMedicationChartEntryCommand(Guid IpdRegistrationId, Guid NoteId, Guid ApplicationId, Guid UserId, SaveIpdMedicationChartEntryRequest Request)
    : IRequest<IpdMedicationChartEntryDto>, IBusinessAction, IActionLogContext
{
    public string ActionName => "IPD Drug Chart Entry Update";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; noteType=medication; noteId={NoteId}";
}

public sealed record DeleteIpdMedicationChartEntryCommand(Guid IpdRegistrationId, Guid NoteId, Guid ApplicationId, Guid UserId)
    : IRequest, IBusinessAction, IActionLogContext, IIpdEntryDeleteCommand
{
    public string ActionName => "IPD Drug Chart Entry Delete";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; noteType=medication; noteId={NoteId}";
}

// ── Procedure record ───────────────────────────────────────────────────────────

public sealed record CreateIpdProcedureRecordCommand(Guid IpdRegistrationId, Guid ApplicationId, Guid UserId, SaveIpdProcedureRecordRequest Request)
    : IRequest<IpdProcedureRecordDto>, IBusinessAction, IActionLogContext
{
    public string ActionName => "IPD Procedure Record Create";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; noteType=procedure";
}

public sealed record UpdateIpdProcedureRecordCommand(Guid IpdRegistrationId, Guid NoteId, Guid ApplicationId, Guid UserId, SaveIpdProcedureRecordRequest Request)
    : IRequest<IpdProcedureRecordDto>, IBusinessAction, IActionLogContext
{
    public string ActionName => "IPD Procedure Record Update";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; noteType=procedure; noteId={NoteId}";
}

public sealed record DeleteIpdProcedureRecordCommand(Guid IpdRegistrationId, Guid NoteId, Guid ApplicationId, Guid UserId)
    : IRequest, IBusinessAction, IActionLogContext, IIpdEntryDeleteCommand
{
    public string ActionName => "IPD Procedure Record Delete";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; noteType=procedure; noteId={NoteId}";
}

// ── Lab result sets ────────────────────────────────────────────────────────────

public sealed record CreateIpdLabResultSetCommand(Guid IpdRegistrationId, Guid ApplicationId, Guid UserId, SaveIpdLabResultSetRequest Request)
    : IRequest<IpdLabResultSetDto>, IBusinessAction, IActionLogContext
{
    public string ActionName => "IPD Lab Results Create";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; noteType=lab; valueCount={Request.Values?.Count ?? 0}";
}

public sealed record ReplaceIpdLabResultSetCommand(Guid IpdRegistrationId, Guid ResultSetId, Guid ApplicationId, Guid UserId, SaveIpdLabResultSetRequest Request)
    : IRequest<IpdLabResultSetDto>, IBusinessAction, IActionLogContext
{
    public string ActionName => "IPD Lab Results Update";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; noteType=lab; resultSetId={ResultSetId}; valueCount={Request.Values?.Count ?? 0}";
}

public sealed record DeleteIpdLabResultSetCommand(Guid IpdRegistrationId, Guid ResultSetId, Guid ApplicationId, Guid UserId)
    : IRequest, IBusinessAction, IActionLogContext
{
    public string ActionName => "IPD Lab Results Delete";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; noteType=lab; resultSetId={ResultSetId}";
}
