using TenantCore.Shared.Enums;

namespace TenantCore.Shared.Dtos.IpdClinical;

// One row per admission. The register endpoint returns the complete set for the requested
// range (or every currently-admitted patient); the client does all searching/slicing in memory
// (workspace rule 7). ClinicalRecordStatus is null when no clinical record has been saved yet.
public sealed record IpdAdmissionRegisterRowDto(
    Guid IpdRegistrationId,
    string AdmissionNumber,
    Guid PatientId,
    string PatientName,
    string PatientPhoneNumber,
    int? PatientAgeYears,
    Guid DoctorUserId,
    string DoctorName,
    DateTime AdmissionDate,
    DateTime? DischargeDate,
    IpdStatus Status,
    string? WardName,
    string? RoomNumber,
    string? BedNumber,
    IpdClinicalRecordStatus? ClinicalRecordStatus);
