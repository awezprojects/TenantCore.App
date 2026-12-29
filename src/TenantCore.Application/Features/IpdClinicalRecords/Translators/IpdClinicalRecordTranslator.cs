using TenantCore.Domain.Entities;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Shared.Enums;

namespace TenantCore.Application.Features.IpdClinicalRecords.Translators;

public static class IpdClinicalRecordTranslator
{
    // Spec §2 defaults, offered on a brand-new record (the doctor can remove them).
    public const string DefaultFamilyHistory = "Not Significant";
    public const string DefaultMenstrualHistory = "3-4 days / 30 days / regular";

    public static IpdClinicalRecordDto ToDto(IpdClinicalRecord entity) => new(
        Id: entity.Id,
        IpdRegistrationId: entity.IpdRegistrationId,
        PatientId: entity.PatientId,
        IsNew: false,
        Status: entity.Status,
        DoctorUserId: entity.DoctorUserId,
        DoctorName: entity.DoctorName,
        PatientAgeYears: entity.PatientAgeYears,
        RelativeName: entity.RelativeName,
        RelativeRelation: entity.RelativeRelation,
        Lmp: entity.Lmp,
        EddByLmp: entity.EddByLmp,
        EddByUsg: entity.EddByUsg,
        MenstrualHistory: entity.MenstrualHistory,
        PostNatalPeriod: entity.PostNatalPeriod,
        DischargeType: entity.DischargeType,
        PlannedDischargeAt: entity.PlannedDischargeAt,
        FinalizedAt: entity.FinalizedAt,
        FinalizedByName: entity.FinalizedByName,
        Items: entity.Items
            .OrderBy(i => i.Section).ThenBy(i => i.SortOrder)
            .Select(i => new IpdClinicalRecordItemDto(i.Section, i.Value, i.SortOrder))
            .ToList(),
        Addenda: entity.Addenda
            .OrderBy(a => a.AddedAt)
            .Select(ToAddendumDto)
            .ToList(),
        RowVersion: entity.RowVersion is { Length: > 0 } rv ? Convert.ToBase64String(rv) : null);

    /// <summary>
    /// D11: what a brand-new record opens with — LMP/EDD from the mother's active pregnancy
    /// tenure, age from the patient's date of birth, the relative from the emergency contact,
    /// and the spec's defaults. Nothing here is saved until the doctor's first PUT.
    /// </summary>
    public static IpdClinicalRecordDto ToTemplateDto(IpdRegistration registration, PregnancyTenure? activeTenure, DateOnly today)
    {
        var patient = registration.Patient;
        return new IpdClinicalRecordDto(
            Id: null,
            IpdRegistrationId: registration.Id,
            PatientId: registration.PatientId,
            IsNew: true,
            Status: IpdClinicalRecordStatus.Draft,
            DoctorUserId: registration.DoctorUserId,
            DoctorName: registration.DoctorName,
            PatientAgeYears: ComputeAgeYears(patient?.DateOfBirth, today),
            RelativeName: string.IsNullOrWhiteSpace(patient?.EmergencyContactName) ? null : patient.EmergencyContactName.Trim(),
            RelativeRelation: null,
            Lmp: activeTenure?.Lmp,
            EddByLmp: activeTenure?.EddByLmp,
            EddByUsg: activeTenure?.EddByUsg,
            MenstrualHistory: DefaultMenstrualHistory,
            PostNatalPeriod: null,
            DischargeType: null,
            PlannedDischargeAt: null,
            FinalizedAt: null,
            FinalizedByName: null,
            Items: [new IpdClinicalRecordItemDto(HistoryItemType.FamilyHistory, DefaultFamilyHistory, 0)],
            Addenda: [],
            RowVersion: null);
    }

    public static IpdClinicalRecordAddendumDto ToAddendumDto(IpdClinicalRecordAddendum entity)
        => new(entity.Id, entity.Text, entity.AddedAt, entity.AddedByName);

    /// <summary>Whole years between <paramref name="dateOfBirth"/> and <paramref name="today"/>; null when unknown or in the future.</summary>
    public static int? ComputeAgeYears(DateOnly? dateOfBirth, DateOnly today)
    {
        if (dateOfBirth is not { } dob || dob > today) return null;

        var age = today.Year - dob.Year;
        if (dob > today.AddYears(-age)) age--;
        return age;
    }
}
