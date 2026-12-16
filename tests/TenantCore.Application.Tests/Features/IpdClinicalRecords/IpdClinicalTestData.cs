using TenantCore.Domain.Common;
using TenantCore.Domain.Entities;
using TenantCore.Shared.Enums;

namespace TenantCore.Application.Tests.Features.IpdClinicalRecords;

/// <summary>Builders shared by the ipd-clinical-flow handler/translator tests.</summary>
internal static class IpdClinicalTestData
{
    public static Patient NewPatient(Guid appId, DateOnly? dateOfBirth = null, string? emergencyContactName = null) =>
        Patient.Create(appId, "Sita", "Devi", dateOfBirth, Gender.Female, "9876543210", null, null, null, "12 MG Road",
            emergencyContactName: emergencyContactName);

    public static IpdRegistration NewRegistration(Guid appId, Patient? patient = null, IpdStatus status = IpdStatus.Admitted)
    {
        patient ??= NewPatient(appId);
        var registration = IpdRegistration.Create(
            appId, patient.Id, Guid.NewGuid(), "Dr. Rao", "IPD-20261121-0001", null, "General", "101", "B1", 0, null);
        typeof(IpdRegistration).GetProperty(nameof(IpdRegistration.Patient))!.SetValue(registration, patient);

        if (status == IpdStatus.Discharged) registration.Discharge(null);
        else if (status == IpdStatus.Cancelled) registration.Cancel("Entered by mistake");

        return registration;
    }

    public static IpdClinicalRecord NewRecord(IpdRegistration registration, params (HistoryItemType Section, string Value)[] items)
    {
        var record = IpdClinicalRecord.Create(
            registration.ApplicationId, registration.Id, registration.PatientId, registration.DoctorUserId, registration.DoctorName);
        if (items.Length > 0) record.ReplaceItems(items);
        SetRowVersion(record, [1, 2, 3, 4, 5, 6, 7, 8]);
        return record;
    }

    public static IpdClinicalRecord Finalized(IpdRegistration dischargedRegistration)
    {
        var record = NewRecord(dischargedRegistration, (HistoryItemType.Diagnosis, "Pre-eclampsia"));
        record.Finalize(IpdStatus.Discharged, Guid.NewGuid(), "Dr. Rao");
        return record;
    }

    public static void SetRowVersion(BaseEntity entity, byte[] rowVersion) =>
        typeof(BaseEntity).GetProperty(nameof(BaseEntity.RowVersion))!.SetValue(entity, rowVersion);
}
