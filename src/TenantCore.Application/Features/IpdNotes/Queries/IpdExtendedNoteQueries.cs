using MediatR;
using TenantCore.Application.Features.IpdNotes.Common;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Application.Features.IpdNotes.Queries;

public sealed record GetIpdPvExaminationsQuery(Guid IpdRegistrationId, Guid ApplicationId, DateTime? FromUtc = null, DateTime? ToUtc = null)
    : IRequest<IReadOnlyList<IpdPvExaminationDto>>, IIpdEntryListQuery;

public sealed record GetIpdMedicationChartEntriesQuery(Guid IpdRegistrationId, Guid ApplicationId, DateTime? FromUtc = null, DateTime? ToUtc = null)
    : IRequest<IReadOnlyList<IpdMedicationChartEntryDto>>, IIpdEntryListQuery;

public sealed record GetIpdProcedureRecordsQuery(Guid IpdRegistrationId, Guid ApplicationId, DateTime? FromUtc = null, DateTime? ToUtc = null)
    : IRequest<IReadOnlyList<IpdProcedureRecordDto>>, IIpdEntryListQuery;

// Values grouped into one DTO per set (all values entered together).
public sealed record GetIpdLabResultSetsQuery(Guid IpdRegistrationId, Guid ApplicationId, DateTime? FromUtc = null, DateTime? ToUtc = null)
    : IRequest<IReadOnlyList<IpdLabResultSetDto>>, IIpdEntryListQuery;
