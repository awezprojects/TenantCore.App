using TenantCore.Application.Features.IpdClinicalRecords.Translators;
using TenantCore.Domain.Entities;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Shared.Enums;

namespace TenantCore.Application.Features.IpdClinicalReports.Translators;

public static class IpdClinicalReportTranslator
{
    public static IpdAdmissionRegisterRowDto ToAdmissionRow(
        IpdRegistration registration, IpdClinicalRecordStatus? clinicalRecordStatus, DateOnly today)
    {
        var patient = registration.Patient;
        return new IpdAdmissionRegisterRowDto(
            IpdRegistrationId: registration.Id,
            AdmissionNumber: registration.AdmissionNumber,
            PatientId: registration.PatientId,
            PatientName: patient is null ? string.Empty : $"{patient.FirstName} {patient.LastName}".Trim(),
            PatientPhoneNumber: patient?.PhoneNumber ?? string.Empty,
            PatientAgeYears: IpdClinicalRecordTranslator.ComputeAgeYears(patient?.DateOfBirth, today),
            DoctorUserId: registration.DoctorUserId,
            DoctorName: registration.DoctorName,
            AdmissionDate: registration.AdmissionDate,
            DischargeDate: registration.DischargeDate,
            Status: registration.Status,
            WardName: registration.WardName,
            RoomNumber: registration.RoomNumber,
            BedNumber: registration.BedNumber,
            ClinicalRecordStatus: clinicalRecordStatus);
    }
}
