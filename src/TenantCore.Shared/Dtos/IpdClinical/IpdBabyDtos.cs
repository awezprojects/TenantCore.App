using TenantCore.Shared.Enums;

namespace TenantCore.Shared.Dtos.IpdClinical;

// ipd-clinical-flow (spec §5–§6): one record per baby; twins are two records. A baby belongs to
// the delivery admission and to the mother (server-set, never from a request).

public sealed record IpdBabyRecordDto(
    Guid Id,
    Guid IpdRegistrationId,
    Guid MotherPatientId,
    int BabyOrder,
    Gender Sex,
    DateTime BirthDateTime,
    int WeightGrams,
    ModeOfBirth ModeOfBirth,
    string? MctsNumber,
    bool PrintOnCard,
    string? CertificateNumber,
    DateTime? CertificateIssuedAt,
    DateTime CreatedAt);

public sealed record CreateIpdBabyRecordRequest(
    Gender Sex,
    DateTime BirthDateTime,
    int WeightGrams,
    ModeOfBirth ModeOfBirth,
    string? MctsNumber,
    bool PrintOnCard,
    // D11: on the admission's first baby, close the mother's active pregnancy tenure as Delivered.
    bool ClosePregnancyTenure);

public sealed record UpdateIpdBabyRecordRequest(
    Gender Sex,
    DateTime BirthDateTime,
    int WeightGrams,
    ModeOfBirth ModeOfBirth,
    string? MctsNumber,
    bool PrintOnCard);

// Everything the clinic-style birth certificate prints (spec §6) — returned by the idempotent
// "issue" call, so the print page needs exactly one request per baby.
public sealed record BirthCertificateDto(
    Guid BabyId,
    Guid IpdRegistrationId,
    string CertificateNumber,
    DateTime IssuedAt,
    string MotherName,
    int MotherAgeYears,
    Gender Sex,
    DateTime BirthDateTime,
    int WeightGrams,
    ModeOfBirth ModeOfBirth,
    string? MctsNumber,
    int BabyOrder,
    int BabyCount,
    string DoctorName,
    string? DoctorQualification,
    string? DoctorSpeciality,
    string? DoctorRegistrationNumber);

public sealed record VoidBirthCertificateRequest(string Reason);

// One row per baby, with the mother's details beside it (spec §7 "Delivered patients list").
// Births-by-gender and deliveries-by-type are client-side groupings of the same rows (rule 7).
public sealed record IpdDeliveryRegisterRowDto(
    Guid IpdRegistrationId,
    string AdmissionNumber,
    Guid MotherPatientId,
    string MotherName,
    int? MotherAgeYears,
    string MotherPhoneNumber,
    string? MotherAddress,
    Guid BabyId,
    int BabyOrder,
    Gender Sex,
    DateTime BirthDateTime,
    int WeightGrams,
    ModeOfBirth ModeOfBirth,
    string? MctsNumber,
    string? CertificateNumber);

// Child details block on the delivery discharge card (spec §5): ticked babies only, numbered
// Baby 1, Baby 2 … in birth order.
public sealed record IpdDischargeCardBabyDto(int Number, Gender Sex, int WeightGrams, DateTime BirthDateTime, ModeOfBirth ModeOfBirth);
