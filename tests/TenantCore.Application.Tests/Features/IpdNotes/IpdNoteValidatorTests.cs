using FluentAssertions;
using TenantCore.Application.Features.IpdNotes.Commands;
using TenantCore.Application.Features.IpdNotes.Queries;
using TenantCore.Application.Features.IpdNotes.Validators;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Shared.Enums;

namespace TenantCore.Application.Tests.Features.IpdNotes;

public class IpdClinicalNoteValidatorTests
{
    private readonly CreateIpdClinicalNoteCommandValidator _create = new();
    private readonly UpdateIpdClinicalNoteCommandValidator _update = new();
    private static readonly DateTime At = new(2026, 11, 20, 8, 0, 0, DateTimeKind.Utc);

    private static SaveIpdClinicalNoteRequest Request(params SaveIpdNoteItem[] items) =>
        new(At, "Dr. Rao", "Fair", 98.6m, 88, 120, 80, 98, "S1S2 heard", "Clear", items);

    private static CreateIpdClinicalNoteCommand Create(SaveIpdClinicalNoteRequest r) => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), r);

    [Fact]
    public void ValidNote_Passes() => _create.Validate(Create(Request())).IsValid.Should().BeTrue();

    [Fact]
    public void ListsOnly_NoVitals_Passes()
        => _create.Validate(Create(new SaveIpdClinicalNoteRequest(At, "Dr. Rao", null, null, null, null, null, null, null, null,
            [new SaveIpdNoteItem(HistoryItemType.PerVaginum, "Os 4 cm")]))).IsValid.Should().BeTrue();

    [Fact]
    public void NothingRecorded_Fails()
        => _create.Validate(Create(new SaveIpdClinicalNoteRequest(At, "Dr. Rao", null, null, null, null, null, null, null, null, [])))
            .IsValid.Should().BeFalse();

    [Theory]
    [InlineData(89.9, false)]
    [InlineData(90.0, true)]
    [InlineData(110.0, true)]
    [InlineData(110.1, false)]
    public void Temperature_Boundaries(double temp, bool valid)
        => _create.Validate(Create(Request() with { TemperatureF = (decimal)temp })).IsValid.Should().Be(valid);

    [Theory]
    [InlineData(19, false)]
    [InlineData(20, true)]
    [InlineData(250, true)]
    [InlineData(251, false)]
    public void Pulse_Boundaries(int pulse, bool valid)
        => _create.Validate(Create(Request() with { PulsePerMin = pulse })).IsValid.Should().Be(valid);

    [Fact]
    public void DiastolicNotBelowSystolic_Fails()
        => _create.Validate(Create(Request() with { BpSystolic = 100, BpDiastolic = 100 })).IsValid.Should().BeFalse();

    [Theory]
    [InlineData(HistoryItemType.Diagnosis)]
    [InlineData(HistoryItemType.Sister)]
    public void ListNotOnAProgressNote_Fails(HistoryItemType section)
        => _create.Validate(Create(Request(new SaveIpdNoteItem(section, "Value")))).IsValid.Should().BeFalse();

    [Fact]
    public void DoctorNameWithTitle_Passes_ButMarkupFails()
    {
        _create.Validate(Create(Request() with { SeenByDoctorName = "Dr. A. K. Rao" })).IsValid.Should().BeTrue();
        _create.Validate(Create(Request() with { SeenByDoctorName = "<script>alert(1)</script>" })).IsValid.Should().BeFalse();
        _create.Validate(Create(Request() with { SeenByDoctorName = "" })).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("javascript:alert(1)")]
    [InlineData("<img src=x onerror=alert(1)>")]
    [InlineData("see http://example.com")]
    public void UnsafeText_Fails(string value)
    {
        _create.Validate(Create(Request() with { GeneralCondition = value })).IsValid.Should().BeFalse();
        _create.Validate(Create(Request(new SaveIpdNoteItem(HistoryItemType.PerAbdomen, value)))).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Update_RequiresTheNoteId()
        => _update.Validate(new UpdateIpdClinicalNoteCommand(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), Request()))
            .IsValid.Should().BeFalse();

    // OBS-IPDC-03: list items follow the master list's 2-character minimum, as the chip field does.
    [Theory]
    [InlineData("A", false)]
    [InlineData("Hb", true)]
    public void ListItem_MinimumTwoCharacters(string value, bool valid)
        => _create.Validate(Create(Request(new SaveIpdNoteItem(HistoryItemType.PerAbdomen, value)))).IsValid.Should().Be(valid);
}

public class IpdNursingEntryValidatorTests
{
    private static readonly DateTime At = new(2026, 11, 20, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void NursingNote_ValidAndBoundaries()
    {
        var v = new CreateIpdNursingNoteCommandValidator();
        CreateIpdNursingNoteCommand C(string sister, string note) => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new(At, sister, note));

        v.Validate(C("Sr. Mary", "Catheter removed, voided well")).IsValid.Should().BeTrue();
        v.Validate(C("Sr. Mary", new string('a', 2000))).IsValid.Should().BeTrue();
        v.Validate(C("Sr. Mary", new string('a', 2001))).IsValid.Should().BeFalse();
        v.Validate(C("", "Note")).IsValid.Should().BeFalse();
        v.Validate(C("Sr. Mary", "")).IsValid.Should().BeFalse();
        v.Validate(C("Sr. Mary", "<script>alert(1)</script>")).IsValid.Should().BeFalse();
        v.Validate(C("Sr. Mary", "javascript:alert(1)")).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData(89.9, false)]
    [InlineData(90.0, true)]
    [InlineData(110.0, true)]
    [InlineData(110.1, false)]
    public void Temperature_Boundaries(double temp, bool valid)
        => new CreateIpdTemperatureEntryCommandValidator()
            .Validate(new CreateIpdTemperatureEntryCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new(At, "Sr. Mary", (decimal)temp)))
            .IsValid.Should().Be(valid);

    [Fact]
    public void Monitoring_RulesAndBoundaries()
    {
        var v = new CreateIpdMonitoringEntryCommandValidator();
        CreateIpdMonitoringEntryCommand C(SaveIpdMonitoringEntryRequest r) => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), r);
        var ok = new SaveIpdMonitoringEntryRequest(At, "Sr. Mary", 120, 80, 88, "Mild", 300, 98, "On O2 2 L/min");

        v.Validate(C(ok)).IsValid.Should().BeTrue();
        v.Validate(C(ok with { UrineOutputMl = 5000 })).IsValid.Should().BeTrue();
        v.Validate(C(ok with { UrineOutputMl = 5001 })).IsValid.Should().BeFalse();
        v.Validate(C(ok with { Spo2Percent = 101 })).IsValid.Should().BeFalse();
        v.Validate(C(ok with { BpSystolic = 80, BpDiastolic = 90 })).IsValid.Should().BeFalse();
        v.Validate(C(ok with { Bleeding = "<b>heavy</b>" })).IsValid.Should().BeFalse();
        v.Validate(C(ok with { Other = "javascript:alert(1)" })).IsValid.Should().BeFalse();
        v.Validate(C(new SaveIpdMonitoringEntryRequest(At, "Sr. Mary", null, null, null, null, null, null, null)))
            .IsValid.Should().BeFalse();   // nothing measured
    }

    [Fact]
    public void Delete_RequiresEveryId()
    {
        var v = new DeleteIpdNursingNoteCommandValidator();
        v.Validate(new DeleteIpdNursingNoteCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid())).IsValid.Should().BeTrue();
        v.Validate(new DeleteIpdNursingNoteCommand(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), Guid.NewGuid())).IsValid.Should().BeFalse();
        v.Validate(new DeleteIpdNursingNoteCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, Guid.NewGuid())).IsValid.Should().BeFalse();
    }

    [Fact]
    public void ListQuery_RangeMustBeOrdered()
    {
        var v = new GetIpdMonitoringEntriesQueryValidator();
        v.Validate(new GetIpdMonitoringEntriesQuery(Guid.NewGuid(), Guid.NewGuid())).IsValid.Should().BeTrue();
        v.Validate(new GetIpdMonitoringEntriesQuery(Guid.NewGuid(), Guid.NewGuid(), At, At.AddDays(1))).IsValid.Should().BeTrue();
        v.Validate(new GetIpdMonitoringEntriesQuery(Guid.NewGuid(), Guid.NewGuid(), At, At)).IsValid.Should().BeFalse();
    }
}
