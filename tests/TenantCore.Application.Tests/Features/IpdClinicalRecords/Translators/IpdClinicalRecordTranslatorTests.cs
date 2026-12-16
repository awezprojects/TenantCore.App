using FluentAssertions;
using TenantCore.Application.Features.IpdClinicalRecords.Translators;
using TenantCore.Shared.Enums;
using static TenantCore.Application.Tests.Features.IpdClinicalRecords.IpdClinicalTestData;

namespace TenantCore.Application.Tests.Features.IpdClinicalRecords.Translators;

public class IpdClinicalRecordTranslatorTests
{
    private readonly Guid _appId = Guid.NewGuid();

    [Fact]
    public void ToDto_MapsEveryFieldItemsInSectionOrderAndBase64RowVersion()
    {
        var registration = NewRegistration(_appId);
        var record = NewRecord(registration,
            (HistoryItemType.Diagnosis, "B diagnosis"),
            (HistoryItemType.Diagnosis, "A diagnosis"),
            (HistoryItemType.FamilyHistory, "Not Significant"));
        record.UpdateDetails(registration.DoctorUserId, "Dr. Rao", 30, "Ramesh", "Husband",
            new DateOnly(2026, 2, 1), null, new DateOnly(2026, 11, 9), "Regular", "Uneventful", "Discharged, improved",
            new DateTime(2026, 11, 20, 6, 0, 0, DateTimeKind.Utc));

        var dto = IpdClinicalRecordTranslator.ToDto(record);

        dto.Id.Should().Be(record.Id);
        dto.IsNew.Should().BeFalse();
        dto.IpdRegistrationId.Should().Be(registration.Id);
        dto.PatientId.Should().Be(registration.PatientId);
        dto.PatientAgeYears.Should().Be(30);
        dto.RelativeName.Should().Be("Ramesh");
        dto.RelativeRelation.Should().Be("Husband");
        dto.EddByLmp.Should().Be(new DateOnly(2026, 2, 1).AddDays(280));
        dto.EddByUsg.Should().Be(new DateOnly(2026, 11, 9));
        dto.PostNatalPeriod.Should().Be("Uneventful");
        dto.DischargeType.Should().Be("Discharged, improved");
        dto.PlannedDischargeAt.Should().Be(new DateTime(2026, 11, 20, 6, 0, 0, DateTimeKind.Utc));
        dto.Items.Where(i => i.Section == HistoryItemType.Diagnosis).Select(i => i.Value)
            .Should().Equal("B diagnosis", "A diagnosis");   // entered order, not alphabetical
        dto.RowVersion.Should().Be(Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8]));
    }

    [Theory]
    [InlineData(2000, 1, 15, 2026, 1, 14, 25)]   // day before birthday
    [InlineData(2000, 1, 15, 2026, 1, 15, 26)]   // on birthday
    [InlineData(2000, 2, 29, 2026, 2, 28, 25)]   // leap-day birthday, non-leap year
    public void ComputeAgeYears_HandlesBirthdayBoundaries(int by, int bm, int bd, int ty, int tm, int td, int expected)
        => IpdClinicalRecordTranslator.ComputeAgeYears(new DateOnly(by, bm, bd), new DateOnly(ty, tm, td)).Should().Be(expected);

    [Fact]
    public void ComputeAgeYears_UnknownOrFutureDateOfBirth_ReturnsNull()
    {
        var today = new DateOnly(2026, 11, 21);
        IpdClinicalRecordTranslator.ComputeAgeYears(null, today).Should().BeNull();
        IpdClinicalRecordTranslator.ComputeAgeYears(today.AddDays(1), today).Should().BeNull();
    }

    [Fact]
    public void ToTemplateDto_NoPatientDetails_LeavesAgeAndRelativeBlank()
    {
        var registration = NewRegistration(_appId);

        var dto = IpdClinicalRecordTranslator.ToTemplateDto(registration, null, new DateOnly(2026, 11, 21));

        dto.IsNew.Should().BeTrue();
        dto.Status.Should().Be(IpdClinicalRecordStatus.Draft);
        dto.PatientAgeYears.Should().BeNull();
        dto.RelativeName.Should().BeNull();
        dto.Addenda.Should().BeEmpty();
    }
}
