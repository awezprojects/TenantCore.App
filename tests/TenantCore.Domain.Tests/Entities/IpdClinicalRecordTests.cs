using FluentAssertions;
using TenantCore.Domain.Entities;
using TenantCore.Shared.Enums;

namespace TenantCore.Domain.Tests.Entities;

public class IpdClinicalRecordTests
{
    private static readonly Guid AppId = Guid.NewGuid();

    private static IpdClinicalRecord NewRecord() =>
        IpdClinicalRecord.Create(AppId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Dr. Rao");

    private static void UpdateWith(IpdClinicalRecord record, DateOnly? lmp = null, DateOnly? eddByLmp = null) =>
        record.UpdateDetails(Guid.NewGuid(), "Dr. Rao", 28, " Ramesh ", "Husband", lmp, eddByLmp, null,
            "3-4 days / 30 days / regular", null, "  ", null);

    [Fact]
    public void Create_SetsTenantAndDraftStatus()
    {
        var record = NewRecord();

        record.Id.Should().NotBeEmpty();
        record.ApplicationId.Should().Be(AppId);
        record.Status.Should().Be(IpdClinicalRecordStatus.Draft);
        record.IsFinalized.Should().BeFalse();
        record.Items.Should().BeEmpty();
    }

    [Fact]
    public void UpdateDetails_TrimsTextAndBlanksBecomeNull()
    {
        var record = NewRecord();

        UpdateWith(record);

        record.RelativeName.Should().Be("Ramesh");
        record.DischargeType.Should().BeNull();
        record.PatientAgeYears.Should().Be(28);
    }

    [Fact]
    public void UpdateDetails_EddByLmpBlank_DefaultsToLmpPlus280Days()
    {
        var record = NewRecord();
        var lmp = new DateOnly(2026, 2, 1);

        UpdateWith(record, lmp: lmp);

        record.EddByLmp.Should().Be(lmp.AddDays(280));
    }

    [Fact]
    public void UpdateDetails_EddByLmpGiven_KeepsGivenValue()
    {
        var record = NewRecord();
        var lmp = new DateOnly(2026, 2, 1);
        var edd = new DateOnly(2026, 11, 10);

        UpdateWith(record, lmp: lmp, eddByLmp: edd);

        record.EddByLmp.Should().Be(edd);
    }

    [Fact]
    public void ReplaceItems_EveryItemCarriesTheRecordsApplicationId_D12()
    {
        var record = NewRecord();

        record.ReplaceItems([(HistoryItemType.Diagnosis, "Pre-eclampsia"), (HistoryItemType.FamilyHistory, "Not Significant")]);

        record.Items.Should().HaveCount(2);
        record.Items.Should().OnlyContain(i => i.ApplicationId == record.ApplicationId && i.IpdClinicalRecordId == record.Id);
    }

    [Fact]
    public void ReplaceItems_TrimsDropsBlanksAndDeduplicatesWithinSectionKeepingOrder()
    {
        var record = NewRecord();

        record.ReplaceItems(
        [
            (HistoryItemType.Diagnosis, " Pre-eclampsia "),
            (HistoryItemType.Diagnosis, "   "),
            (HistoryItemType.Diagnosis, "pre-eclampsia"),
            (HistoryItemType.Diagnosis, "Anaemia"),
            (HistoryItemType.Complication, "Anaemia")
        ]);

        var diagnoses = record.Items.Where(i => i.Section == HistoryItemType.Diagnosis).OrderBy(i => i.SortOrder).ToList();
        diagnoses.Select(i => i.Value).Should().Equal("Pre-eclampsia", "Anaemia");
        diagnoses.Select(i => i.SortOrder).Should().Equal(0, 1);
        record.Items.Should().ContainSingle(i => i.Section == HistoryItemType.Complication);
    }

    [Fact]
    public void ReplaceItems_ReplacesThePreviousItems()
    {
        var record = NewRecord();
        record.ReplaceItems([(HistoryItemType.Diagnosis, "Old")]);

        record.ReplaceItems([(HistoryItemType.Diagnosis, "New")]);

        record.Items.Should().ContainSingle().Which.Value.Should().Be("New");
    }

    [Theory]
    [InlineData(HistoryItemType.SurgicalHistory)]
    [InlineData(HistoryItemType.Sister)]
    [InlineData(HistoryItemType.Drug)]
    public void ReplaceItems_SectionNotOnTheRecord_Throws(HistoryItemType section)
    {
        var record = NewRecord();

        var act = () => record.ReplaceItems([(section, "Value")]);

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void ReplaceItems_MoreThanMaxPerSection_Throws()
    {
        var record = NewRecord();
        var items = Enumerable.Range(0, IpdClinicalRecord.MaxItemsPerSection + 1)
            .Select(i => (HistoryItemType.Diagnosis, $"Diagnosis {i}"));

        var act = () => record.ReplaceItems(items);

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Finalize_DischargedWithDiagnosis_LocksRecord()
    {
        var record = NewRecord();
        record.ReplaceItems([(HistoryItemType.Diagnosis, "Pre-eclampsia")]);
        var userId = Guid.NewGuid();

        record.Finalize(IpdStatus.Discharged, userId, "Dr. Rao");

        record.Status.Should().Be(IpdClinicalRecordStatus.Finalized);
        record.FinalizedByUserId.Should().Be(userId);
        record.FinalizedByName.Should().Be("Dr. Rao");
        record.FinalizedAt.Should().NotBeNull();
    }

    [Fact]
    public void Finalize_StillAdmitted_Throws()
    {
        var record = NewRecord();
        record.ReplaceItems([(HistoryItemType.Diagnosis, "Pre-eclampsia")]);

        var act = () => record.Finalize(IpdStatus.Admitted, Guid.NewGuid(), "Dr. Rao");

        act.Should().Throw<InvalidOperationException>().WithMessage("*Discharge*");
    }

    [Fact]
    public void Finalize_NoDiagnosis_Throws()
    {
        var record = NewRecord();
        record.ReplaceItems([(HistoryItemType.FamilyHistory, "Not Significant")]);

        var act = () => record.Finalize(IpdStatus.Discharged, Guid.NewGuid(), "Dr. Rao");

        act.Should().Throw<InvalidOperationException>().WithMessage("*diagnosis*");
    }

    [Fact]
    public void AfterFinalize_UpdateAndReplaceItemsAndFinalize_AllThrow()
    {
        var record = NewRecord();
        record.ReplaceItems([(HistoryItemType.Diagnosis, "Pre-eclampsia")]);
        record.Finalize(IpdStatus.Discharged, Guid.NewGuid(), "Dr. Rao");

        ((Action)(() => UpdateWith(record))).Should().Throw<InvalidOperationException>();
        ((Action)(() => record.ReplaceItems([]))).Should().Throw<InvalidOperationException>();
        ((Action)(() => record.Finalize(IpdStatus.Discharged, Guid.NewGuid(), "x"))).Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void AddAddendum_OnDraft_Throws()
    {
        var record = NewRecord();

        var act = () => record.AddAddendum("Late note", Guid.NewGuid(), "Dr. Rao");

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void AddAddendum_OnFinalized_AppendsWithTenantAndAuthor_D12()
    {
        var record = NewRecord();
        record.ReplaceItems([(HistoryItemType.Diagnosis, "Pre-eclampsia")]);
        record.Finalize(IpdStatus.Discharged, Guid.NewGuid(), "Dr. Rao");
        var userId = Guid.NewGuid();

        var addendum = record.AddAddendum("  Hb report received: 11.2  ", userId, "Dr. Mehta");

        record.Addenda.Should().ContainSingle();
        addendum.Text.Should().Be("Hb report received: 11.2");
        addendum.ApplicationId.Should().Be(record.ApplicationId);
        addendum.IpdClinicalRecordId.Should().Be(record.Id);
        addendum.AddedByUserId.Should().Be(userId);
        addendum.AddedByName.Should().Be("Dr. Mehta");
    }
}
