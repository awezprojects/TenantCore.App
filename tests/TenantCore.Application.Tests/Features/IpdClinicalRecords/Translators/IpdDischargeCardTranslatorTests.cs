using FluentAssertions;
using TenantCore.Application.Features.IpdClinicalRecords.Translators;
using TenantCore.Domain.Entities;
using TenantCore.Shared.Enums;
using static TenantCore.Application.Tests.Features.IpdClinicalRecords.IpdClinicalTestData;

namespace TenantCore.Application.Tests.Features.IpdClinicalRecords.Translators;

public class IpdDischargeCardTranslatorTests
{
    private readonly Guid _appId = Guid.NewGuid();

    private IpdClinicalRecord FullRecord(IpdRegistration registration)
    {
        var record = NewRecord(registration,
            (HistoryItemType.AdviceOnDischarge, "Review after 7 days"),
            (HistoryItemType.ConditionAtDischarge, "Mother and baby stable"),
            (HistoryItemType.Complication, "None"),
            (HistoryItemType.TreatedWith, "IV fluids"),
            (HistoryItemType.ProcedureDone, "LSCS"),
            (HistoryItemType.ModeOfDelivery, "LSCS"),
            (HistoryItemType.ClinicalExamination, "Pallor absent"),
            (HistoryItemType.Investigation, "Hb"),
            (HistoryItemType.ObstetricHistory, "G2P1L1"),
            (HistoryItemType.FamilyHistory, "Not Significant"),
            (HistoryItemType.PastMedicalHistory, "Hypothyroidism"),
            (HistoryItemType.PresentingComplaint, "Labour pains"),
            (HistoryItemType.Diagnosis, "Previous LSCS in labour"),
            (HistoryItemType.Instruction, "Nil by mouth"));
        typeof(IpdClinicalRecord).GetProperty(nameof(IpdClinicalRecord.MenstrualHistory))!.SetValue(record, "Regular");
        typeof(IpdClinicalRecord).GetProperty(nameof(IpdClinicalRecord.PostNatalPeriod))!.SetValue(record, "Uneventful");
        return record;
    }

    [Fact]
    public void NormalCard_FollowsSpecPrintOrder_WithoutDeliveryOnlySections()
    {
        var registration = NewRegistration(_appId);

        var keys = IpdDischargeCardTranslator.BuildSections(FullRecord(registration), DischargeCardType.Normal, includeChildDetails: true)
            .Select(s => s.Key);

        keys.Should().Equal(
            "Diagnosis", "History", "PastHistory", "FamilyHistory", "ObstetricHistory", "MenstrualHistory",
            "Investigation", "ClinicalExamination", "ProcedureDone", "TreatedWith", "Complications",
            "ConditionAtDischarge", "AdviceOnDischarge");
    }

    [Fact]
    public void DeliveryCard_AddsModeOfDeliveryChildDetailsAndPostNatal_DropsComplications()
    {
        var registration = NewRegistration(_appId);

        var keys = IpdDischargeCardTranslator.BuildSections(FullRecord(registration), DischargeCardType.Delivery, includeChildDetails: true)
            .Select(s => s.Key).ToList();

        keys.Should().Equal(
            "Diagnosis", "History", "PastHistory", "FamilyHistory", "ObstetricHistory", "MenstrualHistory",
            "Investigation", "ClinicalExamination", "ModeOfDelivery", "ProcedureDone", "TreatedWith",
            IpdDischargeCardTranslator.ChildDetailsKey, "PostNatalPeriod", "ConditionAtDischarge", "AdviceOnDischarge");
    }

    [Fact]
    public void DeliveryCard_NoTickedBabies_OmitsChildDetails()
    {
        var registration = NewRegistration(_appId);

        var keys = IpdDischargeCardTranslator.BuildSections(FullRecord(registration), DischargeCardType.Delivery, includeChildDetails: false)
            .Select(s => s.Key);

        keys.Should().NotContain(IpdDischargeCardTranslator.ChildDetailsKey);
    }

    [Fact]
    public void EmptySections_AreLeftOut_AndInStayInstructionsNeverPrint()
    {
        var registration = NewRegistration(_appId);
        var record = NewRecord(registration, (HistoryItemType.Diagnosis, "Pre-eclampsia"), (HistoryItemType.Instruction, "Nil by mouth"));

        var sections = IpdDischargeCardTranslator.BuildSections(record, DischargeCardType.Normal, includeChildDetails: false);

        sections.Should().ContainSingle().Which.Values.Should().Equal("Pre-eclampsia");
    }

    [Fact]
    public void ToDto_NotDischarged_UsesPlannedDischargeDate()
    {
        var registration = NewRegistration(_appId);
        var record = NewRecord(registration, (HistoryItemType.Diagnosis, "Pre-eclampsia"));
        var planned = new DateTime(2026, 11, 25, 5, 30, 0, DateTimeKind.Utc);
        typeof(IpdClinicalRecord).GetProperty(nameof(IpdClinicalRecord.PlannedDischargeAt))!.SetValue(record, planned);

        var card = IpdDischargeCardTranslator.ToDto(registration, record, null, DischargeCardType.Normal);

        card.DischargeDate.Should().Be(planned);
        card.IsDischarged.Should().BeFalse();
        card.DoctorRegistrationNumber.Should().BeNull();
    }

    [Fact]
    public void ToDto_Discharged_UsesTheActualDischargeDate()
    {
        var registration = NewRegistration(_appId, status: IpdStatus.Discharged);
        var record = NewRecord(registration, (HistoryItemType.Diagnosis, "Pre-eclampsia"));
        typeof(IpdClinicalRecord).GetProperty(nameof(IpdClinicalRecord.PlannedDischargeAt))!
            .SetValue(record, new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc));

        var card = IpdDischargeCardTranslator.ToDto(registration, record, null, DischargeCardType.Normal);

        card.DischargeDate.Should().Be(registration.DischargeDate);
        card.IsDischarged.Should().BeTrue();
    }
}
