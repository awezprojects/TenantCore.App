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

public class GetIpdDischargeCardHandlerTests
{
    private readonly Mock<IIpdRegistrationRepository> _registrations = new();
    private readonly Mock<IIpdClinicalRecordRepository> _records = new();
    private readonly Mock<IDoctorProfileRepository> _doctors = new();
    private readonly Mock<IIpdBabyRecordRepository> _babies = new();
    private readonly Mock<IIpdLabResultRepository> _labs = new();
    private readonly Mock<IApplicationAccessValidator> _access = new();
    private readonly Guid _appId = Guid.NewGuid();

    public GetIpdDischargeCardHandlerTests()
    {
        _access.Setup(a => a.CanAccess(It.IsAny<Guid>())).Returns(true);
        _babies.Setup(b => b.ListForRegistrationAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _labs.Setup(l => l.ListForRegistrationAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
    }

    private GetIpdDischargeCardHandler CreateHandler() =>
        new(_registrations.Object, _records.Object, _doctors.Object, _babies.Object, _labs.Object, _access.Object);

    [Fact]
    public async Task Card_CarriesTheAdmissionsInvestigationValues_Spec4()
    {
        var registration = NewRegistration(_appId);
        var record = NewRecord(registration, (HistoryItemType.Diagnosis, "Anaemia"));
        _registrations.Setup(r => r.GetForClinicAsync(registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(registration);
        _records.Setup(r => r.GetByRegistrationAsync(registration.Id, _appId, false, It.IsAny<CancellationToken>())).ReturnsAsync(record);
        var setId = Guid.NewGuid();
        _labs.Setup(l => l.ListForRegistrationAsync(registration.Id, _appId, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync([IpdLabResult.Create(_appId, registration.Id, registration.AdmissionDate, Guid.NewGuid(), "x", setId, LabTestCode.Hb, null, "8.9", "g/dL")]);

        var card = await CreateHandler().Handle(new GetIpdDischargeCardQuery(registration.Id, _appId, null), CancellationToken.None);

        card.Investigations.Should().ContainSingle().Which.Values.Should().ContainSingle(v => v.Value == "8.9");
    }

    [Fact]
    public async Task AdmissionWithBabies_DefaultsToDeliveryCard_WithTickedBabiesNumberedInBirthOrder()
    {
        var registration = NewRegistration(_appId);
        var record = NewRecord(registration, (HistoryItemType.Diagnosis, "Primigravida at term in labour"));
        _registrations.Setup(r => r.GetForClinicAsync(registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(registration);
        _records.Setup(r => r.GetByRegistrationAsync(registration.Id, _appId, false, It.IsAny<CancellationToken>())).ReturnsAsync(record);
        var born = registration.AdmissionDate.AddHours(3);
        var twin2 = IpdBabyRecord.Create(_appId, registration.Id, registration.PatientId, 2, Gender.Female, born.AddMinutes(4), 2400, ModeOfBirth.Lscs, null, true, Guid.NewGuid());
        var twin1 = IpdBabyRecord.Create(_appId, registration.Id, registration.PatientId, 1, Gender.Male, born, 2600, ModeOfBirth.Lscs, null, true, Guid.NewGuid());
        var unticked = IpdBabyRecord.Create(_appId, registration.Id, registration.PatientId, 3, Gender.Male, born.AddMinutes(9), 2000, ModeOfBirth.Lscs, null, false, Guid.NewGuid());
        _babies.Setup(b => b.ListForRegistrationAsync(registration.Id, _appId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([twin2, twin1, unticked]);

        var card = await CreateHandler().Handle(new GetIpdDischargeCardQuery(registration.Id, _appId, null), CancellationToken.None);

        card.CardType.Should().Be(DischargeCardType.Delivery);
        card.Babies!.Select(b => (b.Number, b.WeightGrams)).Should().Equal((1, 2600), (2, 2400));
        card.Sections.Select(s => s.Key).Should().Contain(IpdDischargeCardTranslator.ChildDetailsKey);
    }

    [Fact]
    public async Task NormalCardRequested_ForADeliveryAdmission_HasNoChildDetails()
    {
        var registration = NewRegistration(_appId);
        var record = NewRecord(registration, (HistoryItemType.Diagnosis, "Pre-eclampsia"));
        _registrations.Setup(r => r.GetForClinicAsync(registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(registration);
        _records.Setup(r => r.GetByRegistrationAsync(registration.Id, _appId, false, It.IsAny<CancellationToken>())).ReturnsAsync(record);
        _babies.Setup(b => b.ListForRegistrationAsync(registration.Id, _appId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([IpdBabyRecord.Create(_appId, registration.Id, registration.PatientId, 1, Gender.Male,
                registration.AdmissionDate, 3000, ModeOfBirth.Normal, null, true, Guid.NewGuid())]);

        var card = await CreateHandler().Handle(new GetIpdDischargeCardQuery(registration.Id, _appId, DischargeCardType.Normal), CancellationToken.None);

        card.Babies.Should().BeEmpty();
        card.Sections.Select(s => s.Key).Should().NotContain(IpdDischargeCardTranslator.ChildDetailsKey);
    }

    [Fact]
    public async Task SavedRecord_BuildsCardWithDoctorRegistrationNumber_DefaultNormal()
    {
        var registration = NewRegistration(_appId);
        var record = NewRecord(registration, (HistoryItemType.Diagnosis, "Pre-eclampsia"), (HistoryItemType.Complication, "None"));
        _registrations.Setup(r => r.GetForClinicAsync(registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(registration);
        _records.Setup(r => r.GetByRegistrationAsync(registration.Id, _appId, false, It.IsAny<CancellationToken>())).ReturnsAsync(record);
        _doctors.Setup(d => d.GetByUserIdAsync(record.DoctorUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(DoctorProfile.Create(record.DoctorUserId, "MMC-12345", Guid.NewGuid(), "MBBS, MS (OBG)"));

        var card = await CreateHandler().Handle(new GetIpdDischargeCardQuery(registration.Id, _appId, null), CancellationToken.None);

        card.CardType.Should().Be(DischargeCardType.Normal);
        card.DoctorRegistrationNumber.Should().Be("MMC-12345");
        card.DoctorQualification.Should().Be("MBBS, MS (OBG)");
        card.PatientName.Should().Be("Sita Devi");
        card.Sections.Select(s => s.Key).Should().Contain(["Diagnosis", "Complications"]);
    }

    [Fact]
    public async Task NoSavedRecord_ThrowsNotFound()
    {
        var registration = NewRegistration(_appId);
        _registrations.Setup(r => r.GetForClinicAsync(registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(registration);
        _records.Setup(r => r.GetByRegistrationAsync(registration.Id, _appId, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IpdClinicalRecord?)null);

        var act = () => CreateHandler().Handle(new GetIpdDischargeCardQuery(registration.Id, _appId, null), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task RegistrationInAnotherClinic_ThrowsNotFound()
    {
        _registrations.Setup(r => r.GetForClinicAsync(It.IsAny<Guid>(), _appId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IpdRegistration?)null);

        var act = () => CreateHandler().Handle(new GetIpdDischargeCardQuery(Guid.NewGuid(), _appId, DischargeCardType.Delivery), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        _records.VerifyNoOtherCalls();
    }
}
