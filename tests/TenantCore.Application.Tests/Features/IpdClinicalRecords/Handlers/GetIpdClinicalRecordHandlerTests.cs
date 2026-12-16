using FluentAssertions;
using Moq;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdClinicalRecords.Handlers;
using TenantCore.Application.Features.IpdClinicalRecords.Queries;
using TenantCore.Application.Features.IpdClinicalRecords.Translators;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Exceptions;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Enums;
using static TenantCore.Application.Tests.Features.IpdClinicalRecords.IpdClinicalTestData;

namespace TenantCore.Application.Tests.Features.IpdClinicalRecords.Handlers;

public class GetIpdClinicalRecordHandlerTests
{
    private readonly Mock<IIpdRegistrationRepository> _registrations = new();
    private readonly Mock<IIpdClinicalRecordRepository> _records = new();
    private readonly Mock<IPregnancyTenureRepository> _tenures = new();
    private readonly Mock<IApplicationAccessValidator> _access = new();
    private readonly Guid _appId = Guid.NewGuid();

    public GetIpdClinicalRecordHandlerTests() => _access.Setup(a => a.CanAccess(It.IsAny<Guid>())).Returns(true);

    private GetIpdClinicalRecordHandler CreateHandler() => new(_registrations.Object, _records.Object, _tenures.Object, _access.Object);

    private IpdRegistration ArrangeRegistration(Patient? patient = null)
    {
        var registration = NewRegistration(_appId, patient);
        _registrations.Setup(r => r.GetForClinicAsync(registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(registration);
        return registration;
    }

    [Fact]
    public async Task SavedRecord_IsReturnedAsIs()
    {
        var registration = ArrangeRegistration();
        var record = NewRecord(registration, (HistoryItemType.Diagnosis, "Pre-eclampsia"));
        _records.Setup(r => r.GetByRegistrationAsync(registration.Id, _appId, false, It.IsAny<CancellationToken>())).ReturnsAsync(record);

        var dto = await CreateHandler().Handle(new GetIpdClinicalRecordQuery(registration.Id, _appId), CancellationToken.None);

        dto.IsNew.Should().BeFalse();
        dto.Id.Should().Be(record.Id);
        dto.Items.Should().ContainSingle(i => i.Value == "Pre-eclampsia");
        dto.RowVersion.Should().NotBeNullOrEmpty();
        _tenures.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task NoRecord_ReturnsTemplatePrefilledFromTenureDobAndEmergencyContact()
    {
        var dob = DateOnly.FromDateTime(DateTime.Today).AddYears(-27);
        var patient = NewPatient(_appId, dob, emergencyContactName: "Ramesh Kumar");
        var registration = ArrangeRegistration(patient);
        _records.Setup(r => r.GetByRegistrationAsync(registration.Id, _appId, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IpdClinicalRecord?)null);
        var lmp = DateOnly.FromDateTime(DateTime.Today).AddDays(-270);
        var tenure = new PregnancyTenure
        {
            PatientId = patient.Id, ApplicationId = _appId, Lmp = lmp, EddByLmp = lmp.AddDays(280), EddByUsg = lmp.AddDays(283)
        };
        _tenures.Setup(t => t.GetActiveForPatientAsync(patient.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(tenure);

        var dto = await CreateHandler().Handle(new GetIpdClinicalRecordQuery(registration.Id, _appId), CancellationToken.None);

        dto.IsNew.Should().BeTrue();
        dto.Id.Should().BeNull();
        dto.RowVersion.Should().BeNull();
        dto.Lmp.Should().Be(lmp);
        dto.EddByLmp.Should().Be(lmp.AddDays(280));
        dto.EddByUsg.Should().Be(lmp.AddDays(283));
        dto.PatientAgeYears.Should().Be(27);
        dto.RelativeName.Should().Be("Ramesh Kumar");
        dto.DoctorName.Should().Be(registration.DoctorName);
        dto.MenstrualHistory.Should().Be(IpdClinicalRecordTranslator.DefaultMenstrualHistory);
        dto.Items.Should().ContainSingle(i => i.Section == HistoryItemType.FamilyHistory && i.Value == IpdClinicalRecordTranslator.DefaultFamilyHistory);
    }

    [Fact]
    public async Task NoRecordAndNoActiveTenure_TemplateHasNoPregnancyDates()
    {
        var registration = ArrangeRegistration();
        _records.Setup(r => r.GetByRegistrationAsync(registration.Id, _appId, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IpdClinicalRecord?)null);
        _tenures.Setup(t => t.GetActiveForPatientAsync(It.IsAny<Guid>(), _appId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((PregnancyTenure?)null);

        var dto = await CreateHandler().Handle(new GetIpdClinicalRecordQuery(registration.Id, _appId), CancellationToken.None);

        dto.Lmp.Should().BeNull();
        dto.EddByLmp.Should().BeNull();
        dto.PatientAgeYears.Should().BeNull();
    }

    [Fact]
    public async Task RegistrationInAnotherClinic_ThrowsNotFound()
    {
        _registrations.Setup(r => r.GetForClinicAsync(It.IsAny<Guid>(), _appId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IpdRegistration?)null);

        var act = () => CreateHandler().Handle(new GetIpdClinicalRecordQuery(Guid.NewGuid(), _appId), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task NoAccessToClinic_ThrowsUnauthorized()
    {
        _access.Setup(a => a.CanAccess(_appId)).Returns(false);

        var act = () => CreateHandler().Handle(new GetIpdClinicalRecordQuery(Guid.NewGuid(), _appId), CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }
}
