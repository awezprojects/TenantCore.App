using TenantCore.Domain.Entities;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Shared.Enums;

namespace TenantCore.Application.Features.IpdClinicalRecords.Translators;

/// <summary>
/// The ONLY place the discharge-card body order (spec §4) and the normal/delivery differences
/// are defined. The Blazor preview and the print page both render the resulting Sections as-is.
/// Empty sections are left out — the card never prints a heading with nothing under it.
/// </summary>
public static class IpdDischargeCardTranslator
{
    public const string ChildDetailsKey = "ChildDetails";

    private enum Source { Items, MenstrualHistory, PostNatalPeriod, ChildDetails }

    private sealed record SectionSpec(
        string Key, string Title, Source Source, HistoryItemType? ItemSection, DischargeCardType? OnlyOn);

    // Spec §4 print order. OnlyOn = null → printed on both card types.
    private static readonly IReadOnlyList<SectionSpec> PrintOrder =
    [
        new("Diagnosis",            "Diagnosis",              Source.Items, HistoryItemType.Diagnosis,            null),
        new("History",              "History",                Source.Items, HistoryItemType.PresentingComplaint,  null),
        new("PastHistory",          "Past History",           Source.Items, HistoryItemType.PastMedicalHistory,   null),
        new("FamilyHistory",        "Family History",         Source.Items, HistoryItemType.FamilyHistory,        null),
        new("ObstetricHistory",     "Obstetric History",      Source.Items, HistoryItemType.ObstetricHistory,     null),
        new("MenstrualHistory",     "Menstrual History",      Source.MenstrualHistory, null,                      null),
        new("Investigation",        "Investigation",          Source.Items, HistoryItemType.Investigation,        null),
        new("ClinicalExamination",  "Clinical Examination",   Source.Items, HistoryItemType.ClinicalExamination,  null),
        new("ModeOfDelivery",       "Mode of Delivery",       Source.Items, HistoryItemType.ModeOfDelivery,       DischargeCardType.Delivery),
        new("ProcedureDone",        "Procedure Done",         Source.Items, HistoryItemType.ProcedureDone,        null),
        new("TreatedWith",          "Treated With",           Source.Items, HistoryItemType.TreatedWith,          null),
        new("Complications",        "Complications",          Source.Items, HistoryItemType.Complication,         DischargeCardType.Normal),
        new(ChildDetailsKey,        "Child Details",          Source.ChildDetails, null,                          DischargeCardType.Delivery),
        new("PostNatalPeriod",      "Post-natal Period",      Source.PostNatalPeriod, null,                       DischargeCardType.Delivery),
        new("ConditionAtDischarge", "Condition at Discharge", Source.Items, HistoryItemType.ConditionAtDischarge, null),
        new("AdviceOnDischarge",    "Advice on Discharge",    Source.Items, HistoryItemType.AdviceOnDischarge,    null)
    ];

    /// <param name="includeChildDetails">
    /// True when the admission has at least one baby ticked "print on card" (Phase 2). The
    /// ChildDetails section carries no Values — the view renders the babies in its place.
    /// </param>
    public static IpdDischargeCardDto ToDto(
        IpdRegistration registration,
        IpdClinicalRecord record,
        DoctorProfile? doctorProfile,
        DischargeCardType cardType,
        IReadOnlyList<IpdDischargeCardBabyDto>? tickedBabies = null)
    {
        var patient = registration.Patient;
        var babies = cardType == DischargeCardType.Delivery ? tickedBabies ?? [] : [];
        var includeChildDetails = babies.Count > 0;
        var patientName = patient is null ? string.Empty : $"{patient.FirstName} {patient.LastName}".Trim();

        return new IpdDischargeCardDto(
            IpdRegistrationId: registration.Id,
            CardType: cardType,
            IsFinalized: record.IsFinalized,
            IsDischarged: registration.Status == IpdStatus.Discharged,
            AdmissionNumber: registration.AdmissionNumber,
            PatientId: registration.PatientId,
            PatientName: patientName,
            PatientAgeYears: record.PatientAgeYears,
            RelativeName: record.RelativeName,
            RelativeRelation: record.RelativeRelation,
            AdmissionDate: registration.AdmissionDate,
            DischargeDate: registration.DischargeDate ?? record.PlannedDischargeAt,
            Lmp: record.Lmp,
            EddByLmp: record.EddByLmp,
            EddByUsg: record.EddByUsg,
            DischargeType: record.DischargeType,
            Sections: BuildSections(record, cardType, includeChildDetails),
            Addenda: record.Addenda.OrderBy(a => a.AddedAt).Select(IpdClinicalRecordTranslator.ToAddendumDto).ToList(),
            DoctorUserId: record.DoctorUserId,
            DoctorName: record.DoctorName,
            DoctorQualification: doctorProfile?.QualificationDetails,
            DoctorSpeciality: doctorProfile?.Speciality?.Name ?? doctorProfile?.Specialty,
            DoctorRegistrationNumber: string.IsNullOrWhiteSpace(doctorProfile?.RegistrationNumber) ? null : doctorProfile.RegistrationNumber,
            Babies: babies);
    }

    public static IReadOnlyList<IpdDischargeCardSectionDto> BuildSections(
        IpdClinicalRecord record, DischargeCardType cardType, bool includeChildDetails)
    {
        var bySection = record.Items
            .GroupBy(i => i.Section)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.OrderBy(i => i.SortOrder).Select(i => i.Value).ToList());

        var sections = new List<IpdDischargeCardSectionDto>();
        foreach (var spec in PrintOrder)
        {
            if (spec.OnlyOn is { } onlyOn && onlyOn != cardType) continue;

            IReadOnlyList<string> values = spec.Source switch
            {
                Source.Items => bySection.TryGetValue(spec.ItemSection!.Value, out var v) ? v : [],
                Source.MenstrualHistory => Single(record.MenstrualHistory),
                Source.PostNatalPeriod => Single(record.PostNatalPeriod),
                _ => []
            };

            if (spec.Source == Source.ChildDetails)
            {
                if (includeChildDetails)
                    sections.Add(new IpdDischargeCardSectionDto(spec.Key, spec.Title, []));
                continue;
            }

            if (values.Count > 0)
                sections.Add(new IpdDischargeCardSectionDto(spec.Key, spec.Title, values));
        }

        return sections;
    }

    private static IReadOnlyList<string> Single(string? value) =>
        string.IsNullOrWhiteSpace(value) ? [] : [value];
}
