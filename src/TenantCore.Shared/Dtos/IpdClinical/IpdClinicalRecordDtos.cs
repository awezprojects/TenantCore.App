using TenantCore.Shared.Enums;

namespace TenantCore.Shared.Dtos.IpdClinical;

// ── Read ─────────────────────────────────────────────────────────────────────

public sealed record IpdClinicalRecordItemDto(HistoryItemType Section, string Value, int SortOrder);

public sealed record IpdClinicalRecordAddendumDto(Guid Id, string Text, DateTime AddedAt, string AddedByName);

// IsNew = true means no record has been saved for this admission yet: Id and RowVersion are
// null and every field is a prefilled template (active pregnancy tenure, patient DOB,
// emergency contact, spec defaults) for the doctor to review before the first save (D11).
public sealed record IpdClinicalRecordDto(
    Guid? Id,
    Guid IpdRegistrationId,
    Guid PatientId,
    bool IsNew,
    IpdClinicalRecordStatus Status,
    Guid DoctorUserId,
    string DoctorName,
    int? PatientAgeYears,
    string? RelativeName,
    string? RelativeRelation,
    DateOnly? Lmp,
    DateOnly? EddByLmp,
    DateOnly? EddByUsg,
    string? MenstrualHistory,
    string? PostNatalPeriod,
    string? DischargeType,
    DateTime? PlannedDischargeAt,
    DateTime? FinalizedAt,
    string? FinalizedByName,
    IReadOnlyList<IpdClinicalRecordItemDto> Items,
    IReadOnlyList<IpdClinicalRecordAddendumDto> Addenda,
    string? RowVersion);

// ── Write ────────────────────────────────────────────────────────────────────

// Item order inside each section = list order. The treating doctor is NOT in the request:
// the server always copies it from the admission (so the card footer can never name an
// arbitrary user).
public sealed record SaveIpdClinicalRecordItem(HistoryItemType Section, string Value);

public sealed record SaveIpdClinicalRecordRequest(
    int? PatientAgeYears,
    string? RelativeName,
    string? RelativeRelation,
    DateOnly? Lmp,
    DateOnly? EddByLmp,
    DateOnly? EddByUsg,
    string? MenstrualHistory,
    string? PostNatalPeriod,
    string? DischargeType,
    DateTime? PlannedDischargeAt,
    IReadOnlyList<SaveIpdClinicalRecordItem> Items,
    string? RowVersion);

public sealed record FinalizeIpdClinicalRecordRequest(string? RowVersion);

public sealed record AddIpdClinicalRecordAddendumRequest(string Text);
