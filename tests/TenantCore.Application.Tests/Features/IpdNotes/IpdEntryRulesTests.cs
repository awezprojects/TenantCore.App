using FluentAssertions;
using TenantCore.Application.Features.IpdNotes.Services;
using TenantCore.Domain.Exceptions;
using TenantCore.Shared.Enums;
using static TenantCore.Application.Tests.Features.IpdClinicalRecords.IpdClinicalTestData;

namespace TenantCore.Application.Tests.Features.IpdNotes;

public class IpdEntryRulesTests
{
    private readonly Guid _appId = Guid.NewGuid();

    [Fact]
    public void TimeDuringTheStay_IsAcceptedAndReturnedAsUtc()
    {
        var registration = NewRegistration(_appId);
        var now = registration.AdmissionDate.AddHours(5);
        var local = DateTime.SpecifyKind(registration.AdmissionDate.AddHours(2), DateTimeKind.Unspecified);

        var result = IpdEntryRules.ValidRecordedAt(local, registration, now);

        result.Kind.Should().Be(DateTimeKind.Utc);
        result.Should().Be(DateTime.SpecifyKind(local, DateTimeKind.Utc));
    }

    [Fact]
    public void LocalKind_IsConvertedToUtc()
    {
        var registration = NewRegistration(_appId);
        var recorded = registration.AdmissionDate.AddHours(1).ToLocalTime();

        var result = IpdEntryRules.ValidRecordedAt(recorded, registration, registration.AdmissionDate.AddHours(3));

        result.Should().Be(recorded.ToUniversalTime());
    }

    [Fact]
    public void FutureTime_Fails()
    {
        var registration = NewRegistration(_appId);
        var now = registration.AdmissionDate.AddHours(5);

        var act = () => IpdEntryRules.ValidRecordedAt(now.AddMinutes(10), registration, now);

        act.Should().Throw<DomainValidationException>().WithMessage("*future*");
    }

    [Fact]
    public void WithinClockSkew_IsAccepted()
    {
        var registration = NewRegistration(_appId);
        var now = registration.AdmissionDate.AddHours(5);

        var act = () => IpdEntryRules.ValidRecordedAt(now.AddMinutes(4), registration, now);

        act.Should().NotThrow();
    }

    [Fact]
    public void MoreThanADayBeforeAdmission_Fails_ButADayBeforeIsAllowed()
    {
        var registration = NewRegistration(_appId);
        var now = registration.AdmissionDate.AddHours(1);

        ((Action)(() => IpdEntryRules.ValidRecordedAt(registration.AdmissionDate.AddHours(-23), registration, now))).Should().NotThrow();
        ((Action)(() => IpdEntryRules.ValidRecordedAt(registration.AdmissionDate.AddHours(-25), registration, now)))
            .Should().Throw<DomainValidationException>().WithMessage("*before this admission*");
    }

    [Fact]
    public void LateChartingAfterDischarge_IsAllowedForTimesDuringTheStay_ButNotForTimesAfterDischarge()
    {
        var registration = NewRegistration(_appId, status: IpdStatus.Discharged);
        var discharged = registration.DischargeDate!.Value;
        var now = discharged.AddDays(2);

        ((Action)(() => IpdEntryRules.ValidRecordedAt(discharged.AddMinutes(-30), registration, now))).Should().NotThrow();
        ((Action)(() => IpdEntryRules.ValidRecordedAt(discharged.AddMinutes(50), registration, now))).Should().NotThrow();
        ((Action)(() => IpdEntryRules.ValidRecordedAt(discharged.AddHours(2), registration, now)))
            .Should().Throw<DomainValidationException>().WithMessage("*after the patient was discharged*");
    }
}
