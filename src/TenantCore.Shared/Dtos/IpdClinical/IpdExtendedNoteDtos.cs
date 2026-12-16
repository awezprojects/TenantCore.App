using TenantCore.Shared.Enums;

namespace TenantCore.Shared.Dtos.IpdClinical;

// ipd-clinical-flow Phase 3a (spec §3): PV notes, drug chart, investigations, procedures.

// ── PV (vaginal) examination — doctor ──────────────────────────────────────────

public sealed record IpdPvExaminationDto(
    Guid Id, Guid IpdRegistrationId, DateTime RecordedAt, string RecordedByName, DateTime CreatedAt,
    string DoneByName, string? CervicalOs, string? Effacement, string? Station, string? Presentation,
    string? Membranes, string? Pelvis, string? Caput, string? Moulding, string? Others);

public sealed record SaveIpdPvExaminationRequest(
    DateTime RecordedAt, string DoneByName, string? CervicalOs, string? Effacement, string? Station,
    string? Presentation, string? Membranes, string? Pelvis, string? Caput, string? Moulding, string? Others);

// ── Drug chart — nursing roles ─────────────────────────────────────────────────

// MedicineId: picked from the clinic's Medicine master (preferred); null when typed / from the
// Drug fallback list. DrugName is always stored as a snapshot.
public sealed record IpdMedicationChartEntryDto(
    Guid Id, Guid IpdRegistrationId, DateTime RecordedAt, string RecordedByName, DateTime CreatedAt,
    Guid? MedicineId, string DrugName, string? Dose, string? Route, string SisterName);

public sealed record SaveIpdMedicationChartEntryRequest(
    DateTime RecordedAt, Guid? MedicineId, string DrugName, string? Dose, string? Route, string SisterName);

// ── Investigations — doctor. One row per value, grouped as a "set" per entry ───

public sealed record IpdLabResultValueDto(LabTestCode TestCode, string TestName, string Value, string? Unit);

public sealed record IpdLabResultSetDto(
    Guid ResultSetId, Guid IpdRegistrationId, DateTime RecordedAt, string RecordedByName, DateTime CreatedAt,
    IReadOnlyList<IpdLabResultValueDto> Values);

// TestName is required only for LabTestCode.Other.
public sealed record SaveIpdLabResultValue(LabTestCode TestCode, string? TestName, string Value);

public sealed record SaveIpdLabResultSetRequest(DateTime RecordedAt, IReadOnlyList<SaveIpdLabResultValue> Values);

// ── Procedure (OT) record — doctor ─────────────────────────────────────────────

public sealed record IpdProcedureRecordDto(
    Guid Id, Guid IpdRegistrationId, DateTime RecordedAt, string RecordedByName, DateTime CreatedAt,
    string? Notes, IReadOnlyList<IpdNoteItemDto> Items);

public sealed record SaveIpdProcedureRecordRequest(DateTime RecordedAt, string? Notes, IReadOnlyList<SaveIpdNoteItem> Items);
