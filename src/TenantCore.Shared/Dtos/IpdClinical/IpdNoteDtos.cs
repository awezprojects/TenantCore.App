using TenantCore.Shared.Enums;

namespace TenantCore.Shared.Dtos.IpdClinical;

// ipd-clinical-flow (spec §3): repeatable, dated IPD entries. Every DTO carries the shared entry
// fields (Id, RecordedAt, RecordedByName, CreatedAt); the author is always the signed-in user
// resolved on the server (D13), never part of a request. One Save…Request is used for both
// create (POST) and update (PUT).

public sealed record IpdNoteItemDto(HistoryItemType Section, string Value, int SortOrder);

public sealed record SaveIpdNoteItem(HistoryItemType Section, string Value);

// ── Progress (clinical) notes — doctor ─────────────────────────────────────────

public sealed record IpdClinicalNoteDto(
    Guid Id,
    Guid IpdRegistrationId,
    DateTime RecordedAt,
    string RecordedByName,
    DateTime CreatedAt,
    string SeenByDoctorName,
    string? GeneralCondition,
    decimal? TemperatureF,
    int? PulsePerMin,
    int? BpSystolic,
    int? BpDiastolic,
    int? Spo2Percent,
    string? Cvs,
    string? Rs,
    IReadOnlyList<IpdNoteItemDto> Items);

public sealed record SaveIpdClinicalNoteRequest(
    DateTime RecordedAt,
    string SeenByDoctorName,
    string? GeneralCondition,
    decimal? TemperatureF,
    int? PulsePerMin,
    int? BpSystolic,
    int? BpDiastolic,
    int? Spo2Percent,
    string? Cvs,
    string? Rs,
    IReadOnlyList<SaveIpdNoteItem> Items);

// ── Nurse notes — nursing roles ────────────────────────────────────────────────

public sealed record IpdNursingNoteDto(
    Guid Id,
    Guid IpdRegistrationId,
    DateTime RecordedAt,
    string RecordedByName,
    DateTime CreatedAt,
    string SisterName,
    string Note);

public sealed record SaveIpdNursingNoteRequest(DateTime RecordedAt, string SisterName, string Note);

// ── Temperature chart (°F) — nursing roles ─────────────────────────────────────

public sealed record IpdTemperatureEntryDto(
    Guid Id,
    Guid IpdRegistrationId,
    DateTime RecordedAt,
    string RecordedByName,
    DateTime CreatedAt,
    string SisterName,
    decimal TemperatureF);

public sealed record SaveIpdTemperatureEntryRequest(DateTime RecordedAt, string SisterName, decimal TemperatureF);

// ── Monitoring chart — nursing roles ───────────────────────────────────────────

public sealed record IpdMonitoringEntryDto(
    Guid Id,
    Guid IpdRegistrationId,
    DateTime RecordedAt,
    string RecordedByName,
    DateTime CreatedAt,
    string SisterName,
    int? BpSystolic,
    int? BpDiastolic,
    int? PulsePerMin,
    string? Bleeding,
    int? UrineOutputMl,
    int? Spo2Percent,
    string? Other);

public sealed record SaveIpdMonitoringEntryRequest(
    DateTime RecordedAt,
    string SisterName,
    int? BpSystolic,
    int? BpDiastolic,
    int? PulsePerMin,
    string? Bleeding,
    int? UrineOutputMl,
    int? Spo2Percent,
    string? Other);
