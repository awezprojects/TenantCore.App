using FluentAssertions;
using Moq;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdClinicalReports.Handlers;
using TenantCore.Application.Features.IpdClinicalReports.Queries;
using TenantCore.Application.Features.IpdClinicalReports.Validators;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Enums;
using static TenantCore.Application.Tests.Features.IpdClinicalRecords.IpdClinicalTestData;

namespace TenantCore.Application.Tests.Features.IpdClinicalReports;

public class GetIpdAdmissionRegisterHandlerTests
{
    private readonly Mock<IIpdRegistrationRepository> _registrations = new();
    private readonly Mock<IIpdClinicalRecordRepository> _records = new();
    private readonly Mock<IApplicationAccessValidator> _access = new();
    private readonly Guid _appId = Guid.NewGuid();

    public GetIpdAdmissionRegisterHandlerTests() => _access.Setup(a => a.CanAccess(It.IsAny<Guid>())).Returns(true);

    private GetIpdAdmissionRegisterHandler CreateHandler() => new(_registrations.Object, _records.Object, _access.Object);

    [Fact]
    public async Task MapsEachAdmission_WithItsClinicalRecordStatus_OrNullWhenNotStarted()
    {
        var withRecord = NewRegistration(_appId, NewPatient(_appId, DateOnly.FromDateTime(DateTime.Today).AddYears(-30)));
        var withoutRecord = NewRegistration(_appId);
        _registrations.Setup(r => r.GetRegisterAsync(_appId, null, null, true, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync([withRecord, withoutRecord]);
        _records.Setup(r => r.GetStatusesForRegistrationsAsync(It.IsAny<IEnumerable<Guid>>(), _appId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, IpdClinicalRecordStatus> { [withRecord.Id] = IpdClinicalRecordStatus.Draft });

        var rows = await CreateHandler().Handle(new GetIpdAdmissionRegisterQuery(_appId, null, null, true, null), CancellationToken.None);

        rows.Should().HaveCount(2);
        var first = rows.Single(r => r.IpdRegistrationId == withRecord.Id);
        first.ClinicalRecordStatus.Should().Be(IpdClinicalRecordStatus.Draft);
        first.PatientName.Should().Be("Sita Devi");
        first.PatientAgeYears.Should().Be(30);
        first.BedNumber.Should().Be("B1");
        rows.Single(r => r.IpdRegistrationId == withoutRecord.Id).ClinicalRecordStatus.Should().BeNull();
    }

    [Fact]
    public async Task PassesRangeAndPatientThroughToTheTenantFilteredQuery()
    {
        var from = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);
        var to = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
        var patientId = Guid.NewGuid();
        _registrations.Setup(r => r.GetRegisterAsync(_appId, from, to, false, patientId, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _records.Setup(r => r.GetStatusesForRegistrationsAsync(It.IsAny<IEnumerable<Guid>>(), _appId, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        var rows = await CreateHandler().Handle(new GetIpdAdmissionRegisterQuery(_appId, from, to, false, patientId), CancellationToken.None);

        rows.Should().BeEmpty();
        _registrations.Verify(r => r.GetRegisterAsync(_appId, from, to, false, patientId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task NoAccessToClinic_ThrowsUnauthorized()
    {
        _access.Setup(a => a.CanAccess(_appId)).Returns(false);

        var act = () => CreateHandler().Handle(new GetIpdAdmissionRegisterQuery(_appId, null, null, true, null), CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }
}

public class GetIpdAdmissionRegisterQueryValidatorTests
{
    private readonly GetIpdAdmissionRegisterQueryValidator _validator = new();
    private static readonly DateTime From = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void CurrentlyAdmitted_NeedsNoDates()
        => _validator.Validate(new GetIpdAdmissionRegisterQuery(Guid.NewGuid(), null, null, true, null)).IsValid.Should().BeTrue();

    [Fact]
    public void PatientHistory_NeedsNoDates()
        => _validator.Validate(new GetIpdAdmissionRegisterQuery(Guid.NewGuid(), null, null, false, Guid.NewGuid())).IsValid.Should().BeTrue();

    [Fact]
    public void RangeMode_WithoutDates_Fails()
        => _validator.Validate(new GetIpdAdmissionRegisterQuery(Guid.NewGuid(), null, null, false, null)).IsValid.Should().BeFalse();

    [Fact]
    public void FromNotBeforeTo_Fails()
        => _validator.Validate(new GetIpdAdmissionRegisterQuery(Guid.NewGuid(), From, From, false, null)).IsValid.Should().BeFalse();

    [Fact]
    public void Range_AtLimitPasses_OverLimitFails()
    {
        _validator.Validate(new GetIpdAdmissionRegisterQuery(Guid.NewGuid(), From, From.AddDays(366), false, null)).IsValid.Should().BeTrue();
        _validator.Validate(new GetIpdAdmissionRegisterQuery(Guid.NewGuid(), From, From.AddDays(367), false, null)).IsValid.Should().BeFalse();
    }

    [Fact]
    public void EmptyApplicationId_Fails()
        => _validator.Validate(new GetIpdAdmissionRegisterQuery(Guid.Empty, null, null, true, null)).IsValid.Should().BeFalse();
}
