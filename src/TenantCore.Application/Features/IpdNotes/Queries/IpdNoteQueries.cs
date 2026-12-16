using MediatR;
using TenantCore.Application.Features.IpdNotes.Common;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Application.Features.IpdNotes.Queries;

// List queries for one admission's entries, oldest first, optional [FromUtc, ToUtc) window.
// Soft-deleted entries are never returned.

public sealed record GetIpdClinicalNotesQuery(Guid IpdRegistrationId, Guid ApplicationId, DateTime? FromUtc = null, DateTime? ToUtc = null)
    : IRequest<IReadOnlyList<IpdClinicalNoteDto>>, IIpdEntryListQuery;

public sealed record GetIpdNursingNotesQuery(Guid IpdRegistrationId, Guid ApplicationId, DateTime? FromUtc = null, DateTime? ToUtc = null)
    : IRequest<IReadOnlyList<IpdNursingNoteDto>>, IIpdEntryListQuery;

public sealed record GetIpdTemperatureEntriesQuery(Guid IpdRegistrationId, Guid ApplicationId, DateTime? FromUtc = null, DateTime? ToUtc = null)
    : IRequest<IReadOnlyList<IpdTemperatureEntryDto>>, IIpdEntryListQuery;

public sealed record GetIpdMonitoringEntriesQuery(Guid IpdRegistrationId, Guid ApplicationId, DateTime? FromUtc = null, DateTime? ToUtc = null)
    : IRequest<IReadOnlyList<IpdMonitoringEntryDto>>, IIpdEntryListQuery;
