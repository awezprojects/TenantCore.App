using TenantCore.Shared.Enums;

namespace TenantCore.Shared.Dtos.IpdClinical;

// ── Documents (spec §3) ────────────────────────────────────────────────────────

// Metadata only. The file itself is streamed by an authenticated, clinic-checked endpoint (D9) —
// no storage URL (SAS or otherwise) is ever returned to the browser.
public sealed record IpdDocumentDto(
    Guid Id,
    Guid IpdRegistrationId,
    DateTime RecordedAt,
    string RecordedByName,
    DateTime CreatedAt,
    string DisplayName,
    string ContentType,
    long SizeBytes);

// ── Discharge pack (spec §4 "all reports" print, §9.4) ────────────────────────

// Everything the pack print page needs, in ONE response (rule 7). A section the caller did not
// select comes back empty; Card is null when not selected or when no clinical record is saved.
public sealed record IpdDischargePackDto(
    Guid IpdRegistrationId,
    DischargePackSections Sections,
    DateTime? FromUtc,
    DateTime? ToUtc,
    IpdDischargeCardDto? Card,
    IReadOnlyList<IpdClinicalNoteDto> ClinicalNotes,
    IReadOnlyList<IpdPvExaminationDto> PvNotes,
    IReadOnlyList<IpdNursingNoteDto> NursingNotes,
    IReadOnlyList<IpdTemperatureEntryDto> TemperatureEntries,
    IReadOnlyList<IpdMonitoringEntryDto> MonitoringEntries,
    IReadOnlyList<IpdMedicationChartEntryDto> DrugChart,
    IReadOnlyList<IpdLabResultSetDto> Investigations,
    IReadOnlyList<IpdProcedureRecordDto> Procedures);

public sealed record DischargePackDefaultsDto(DischargePackSections Sections);
