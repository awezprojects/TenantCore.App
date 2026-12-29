using TenantCore.Shared.Enums;

namespace TenantCore.Shared.Dtos.IpdClinical;

// One printable block of the card body. Sections arrive already filtered for the card type and
// in spec §4 print order — the view renders them as-is. Key is a stable identifier the view
// can use for a special block (e.g. "ChildDetails", which carries no Values: the view renders
// Babies there instead).
public sealed record IpdDischargeCardSectionDto(string Key, string Title, IReadOnlyList<string> Values);

public sealed record IpdDischargeCardDto(
    Guid IpdRegistrationId,
    DischargeCardType CardType,
    bool IsFinalized,
    bool IsDischarged,
    string AdmissionNumber,
    Guid PatientId,
    string PatientName,
    int? PatientAgeYears,
    string? RelativeName,
    string? RelativeRelation,
    DateTime AdmissionDate,
    // IpdRegistration.DischargeDate once discharged, otherwise the record's PlannedDischargeAt.
    DateTime? DischargeDate,
    DateOnly? Lmp,
    DateOnly? EddByLmp,
    DateOnly? EddByUsg,
    string? DischargeType,
    IReadOnlyList<IpdDischargeCardSectionDto> Sections,
    IReadOnlyList<IpdClinicalRecordAddendumDto> Addenda,
    Guid DoctorUserId,
    string DoctorName,
    string? DoctorQualification,
    string? DoctorSpeciality,
    string? DoctorRegistrationNumber,
    // Phase 2: babies ticked "print on card" (delivery card only; empty otherwise).
    IReadOnlyList<IpdDischargeCardBabyDto>? Babies = null,
    // Phase 3b (spec §4): "the investigation values … follow the card" — every recorded set.
    IReadOnlyList<IpdLabResultSetDto>? Investigations = null);
