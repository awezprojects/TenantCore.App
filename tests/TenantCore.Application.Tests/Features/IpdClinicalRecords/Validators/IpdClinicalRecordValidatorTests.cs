using FluentAssertions;
using TenantCore.Application.Features.IpdClinicalRecords.Commands;
using TenantCore.Application.Features.IpdClinicalRecords.Validators;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Shared.Enums;

namespace TenantCore.Application.Tests.Features.IpdClinicalRecords.Validators;

public class SaveIpdClinicalRecordCommandValidatorTests
{
    private readonly SaveIpdClinicalRecordCommandValidator _validator = new();

    private static SaveIpdClinicalRecordRequest Request(params SaveIpdClinicalRecordItem[] items) => new(
        PatientAgeYears: 29, RelativeName: "Ramesh Kumar", RelativeRelation: "Husband",
        Lmp: DateOnly.FromDateTime(DateTime.Today).AddDays(-200), EddByLmp: null, EddByUsg: null,
        MenstrualHistory: "3-4 days / 30 days / regular", PostNatalPeriod: "Uneventful", DischargeType: "Discharged, improved",
        PlannedDischargeAt: null,
        Items: items.Length > 0 ? items : [new SaveIpdClinicalRecordItem(HistoryItemType.Diagnosis, "Pre-eclampsia")],
        RowVersion: null);

    private static SaveIpdClinicalRecordCommand Command(SaveIpdClinicalRecordRequest request) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), request);

    [Fact]
    public void ValidCommand_Passes() => _validator.Validate(Command(Request())).IsValid.Should().BeTrue();

    [Fact]
    public void ValuesWithClinicalPunctuation_Pass()
        => _validator.Validate(Command(Request(
            new SaveIpdClinicalRecordItem(HistoryItemType.Investigation, "Urine Culture & Sensitivity"),
            new SaveIpdClinicalRecordItem(HistoryItemType.ClinicalExamination, "Per vaginum: os 3 cm, 50% effaced, station -1"))))
            .IsValid.Should().BeTrue();

    [Fact]
    public void EmptyIds_Fail()
    {
        var command = Command(Request());
        _validator.Validate(command with { IpdRegistrationId = Guid.Empty }).IsValid.Should().BeFalse();
        _validator.Validate(command with { ApplicationId = Guid.Empty }).IsValid.Should().BeFalse();
        _validator.Validate(command with { UserId = Guid.Empty }).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(120, true)]
    [InlineData(121, false)]
    [InlineData(-1, false)]
    public void PatientAge_Boundaries(int age, bool valid)
        => _validator.Validate(Command(Request() with { PatientAgeYears = age })).IsValid.Should().Be(valid);

    [Theory]
    [InlineData(HistoryItemType.SurgicalHistory)]
    [InlineData(HistoryItemType.Sister)]
    [InlineData((HistoryItemType)999)]
    public void ItemSectionNotOnTheRecord_Fails(HistoryItemType section)
        => _validator.Validate(Command(Request(new SaveIpdClinicalRecordItem(section, "Value")))).IsValid.Should().BeFalse();

    [Fact]
    public void ItemValueLength_AtLimitPasses_OverLimitFails()
    {
        _validator.Validate(Command(Request(new SaveIpdClinicalRecordItem(HistoryItemType.Diagnosis, new string('a', 256)))))
            .IsValid.Should().BeTrue();
        _validator.Validate(Command(Request(new SaveIpdClinicalRecordItem(HistoryItemType.Diagnosis, new string('a', 257)))))
            .IsValid.Should().BeFalse();
    }

    // OBS-IPDC-03: the API accepted a 1-character item ("A") that the chip field refuses.
    [Theory]
    [InlineData("A", false)]
    [InlineData("  A  ", false)]
    [InlineData("Hb", true)]
    public void ItemValue_MinimumTwoCharacters(string value, bool valid)
        => _validator.Validate(Command(Request(new SaveIpdClinicalRecordItem(HistoryItemType.Diagnosis, value)))).IsValid.Should().Be(valid);

    [Theory]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("javascript:alert(1)")]
    [InlineData("<img src=x onerror=alert(1)>")]
    [InlineData("See http://example.com")]
    public void UnsafeItemValue_Fails(string value)
        => _validator.Validate(Command(Request(new SaveIpdClinicalRecordItem(HistoryItemType.Diagnosis, value)))).IsValid.Should().BeFalse();

    [Theory]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("javascript:alert(1)")]
    public void UnsafeFreeText_Fails(string value)
    {
        _validator.Validate(Command(Request() with { MenstrualHistory = value })).IsValid.Should().BeFalse();
        _validator.Validate(Command(Request() with { PostNatalPeriod = value })).IsValid.Should().BeFalse();
        _validator.Validate(Command(Request() with { DischargeType = value })).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("Ramesh2")]
    [InlineData("<b>Ramesh</b>")]
    public void InvalidRelativeName_Fails(string name)
        => _validator.Validate(Command(Request() with { RelativeName = name })).IsValid.Should().BeFalse();

    [Fact]
    public void MoreThan30ItemsInOneSection_Fails()
    {
        var items = Enumerable.Range(0, 31).Select(i => new SaveIpdClinicalRecordItem(HistoryItemType.Diagnosis, $"Diagnosis {i}")).ToArray();
        _validator.Validate(Command(Request(items))).IsValid.Should().BeFalse();
    }

    [Fact]
    public void MoreThan200ItemsInTotal_Fails()
    {
        var sections = new[]
        {
            HistoryItemType.Diagnosis, HistoryItemType.PresentingComplaint, HistoryItemType.PastMedicalHistory,
            HistoryItemType.FamilyHistory, HistoryItemType.ObstetricHistory, HistoryItemType.Investigation,
            HistoryItemType.ClinicalExamination, HistoryItemType.TreatedWith
        };
        var items = sections.SelectMany(s => Enumerable.Range(0, 26).Select(i => new SaveIpdClinicalRecordItem(s, $"Value {i}"))).ToArray();
        _validator.Validate(Command(Request(items))).IsValid.Should().BeFalse();
    }

    [Fact]
    public void EddOutsideTheWindowAfterLmp_Fails()
    {
        var lmp = DateOnly.FromDateTime(DateTime.Today).AddDays(-100);
        _validator.Validate(Command(Request() with { Lmp = lmp, EddByLmp = lmp.AddDays(239) })).IsValid.Should().BeFalse();
        _validator.Validate(Command(Request() with { Lmp = lmp, EddByUsg = lmp.AddDays(301) })).IsValid.Should().BeFalse();
        _validator.Validate(Command(Request() with { Lmp = lmp, EddByLmp = lmp.AddDays(280) })).IsValid.Should().BeTrue();
    }

    [Fact]
    public void FutureLmp_Fails()
        => _validator.Validate(Command(Request() with { Lmp = DateOnly.FromDateTime(DateTime.Today).AddDays(5) })).IsValid.Should().BeFalse();

    [Fact]
    public void MalformedRowVersion_Fails()
        => _validator.Validate(Command(Request() with { RowVersion = "not base64!" })).IsValid.Should().BeFalse();

    [Fact]
    public void ValidationMessages_NeverEchoTheEnteredValue()
    {
        const string secretish = "<script>Sita Devi 9876543210</script>";
        var result = _validator.Validate(Command(Request(new SaveIpdClinicalRecordItem(HistoryItemType.Diagnosis, secretish))));

        result.Errors.Should().NotBeEmpty();
        result.Errors.Should().OnlyContain(e => !e.ErrorMessage.Contains("9876543210"));
    }
}

public class FinalizeIpdClinicalRecordCommandValidatorTests
{
    private readonly FinalizeIpdClinicalRecordCommandValidator _validator = new();

    [Fact]
    public void ValidCommand_Passes()
        => _validator.Validate(new FinalizeIpdClinicalRecordCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "AQIDBAUGBwg="))
            .IsValid.Should().BeTrue();

    [Theory]
    [InlineData("")]
    [InlineData("not base64!")]
    public void MissingOrMalformedRowVersion_Fails(string rowVersion)
        => _validator.Validate(new FinalizeIpdClinicalRecordCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), rowVersion))
            .IsValid.Should().BeFalse();

    [Fact]
    public void EmptyRegistrationId_Fails()
        => _validator.Validate(new FinalizeIpdClinicalRecordCommand(Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), "AQIDBAUGBwg="))
            .IsValid.Should().BeFalse();
}

public class AddIpdClinicalRecordAddendumCommandValidatorTests
{
    private readonly AddIpdClinicalRecordAddendumCommandValidator _validator = new();

    private static AddIpdClinicalRecordAddendumCommand Command(string text) => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), text);

    [Fact]
    public void ValidText_Passes() => _validator.Validate(Command("Hb report received: 11.2 g/dL")).IsValid.Should().BeTrue();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyText_Fails(string text) => _validator.Validate(Command(text)).IsValid.Should().BeFalse();

    [Fact]
    public void Length_AtLimitPasses_OverLimitFails()
    {
        _validator.Validate(Command(new string('a', 2000))).IsValid.Should().BeTrue();
        _validator.Validate(Command(new string('a', 2001))).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("javascript:alert(1)")]
    [InlineData("<img src=x onerror=alert(1)>")]
    [InlineData("Report at http://example.com")]
    public void UnsafeText_Fails(string text) => _validator.Validate(Command(text)).IsValid.Should().BeFalse();
}
