using FluentAssertions;
using Moq;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdBabies.Commands;
using TenantCore.Application.Features.IpdBabies.Handlers;
using TenantCore.Application.Features.IpdClinicalRecords.Services;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Exceptions;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Shared.Enums;
using static TenantCore.Application.Tests.Features.IpdClinicalRecords.IpdClinicalTestData;

namespace TenantCore.Application.Tests.Features.IpdBabies;

public class IpdBabyHandlerTests
{
    private readonly Mock<IIpdClinicalWriteGuard> _guard = new();
    private readonly Mock<IIpdBabyRecordRepository> _babies = new();
    private readonly Mock<IPregnancyTenureRepository> _tenures = new();
    private readonly Guid _appId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly IpdRegistration _registration;

    public IpdBabyHandlerTests()
    {
        _registration = NewRegistration(_appId);
        typeof(IpdRegistration).GetProperty(nameof(IpdRegistration.AdmissionDate))!.SetValue(_registration, DateTime.UtcNow.AddDays(-1));
        _guard.Setup(g => g.EnsureWritableAsync(_registration.Id, _appId, IpdClinicalWriteKind.Baby, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_registration);
        _babies.Setup(b => b.ListForRegistrationAsync(_registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync([]);
    }

    private DateTime Born => _registration.AdmissionDate.AddHours(4);

    private CreateIpdBabyRecordCommand Create(bool closeTenure = true, ModeOfBirth mode = ModeOfBirth.Normal) =>
        new(_registration.Id, _appId, _userId, new CreateIpdBabyRecordRequest(Gender.Female, Born, 3100, mode, "123", true, closeTenure));

    private CreateIpdBabyRecordHandler CreateHandler() => new(_guard.Object, _babies.Object, _tenures.Object);

    [Fact]
    public async Task Create_FirstBaby_OrderOne_MotherFromAdmission_ClosesActiveTenureAsDelivered()
    {
        IpdBabyRecord? added = null;
        _babies.Setup(b => b.AddAsync(It.IsAny<IpdBabyRecord>(), It.IsAny<CancellationToken>()))
            .Callback<IpdBabyRecord, CancellationToken>((b, _) => added = b);
        var tenure = new PregnancyTenure { PatientId = _registration.PatientId, ApplicationId = _appId, Lmp = new DateOnly(2026, 2, 1), EddByLmp = new DateOnly(2026, 11, 8) };
        _tenures.Setup(t => t.GetActiveForPatientAsync(_registration.PatientId, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(tenure);

        var dto = await CreateHandler().Handle(Create(), CancellationToken.None);

        added!.BabyOrder.Should().Be(1);
        added.MotherPatientId.Should().Be(_registration.PatientId);
        added.ApplicationId.Should().Be(_appId);
        dto.BirthDateTime.Should().Be(Born);
        tenure.Status.Should().Be(PregnancyTenureStatus.Closed);
        tenure.Outcome.Should().Be(PregnancyOutcome.Delivered);
        tenure.ClosedAt.Should().NotBeNull();
        _tenures.Verify(t => t.Update(tenure), Times.Once);
        _babies.Verify(b => b.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Create_SecondBaby_NextOrder_AndTheTenureIsLeftAlone()
    {
        var first = IpdBabyRecord.Create(_appId, _registration.Id, _registration.PatientId, 1, Gender.Male, Born, 2700, ModeOfBirth.Lscs, null, true, _userId);
        _babies.Setup(b => b.ListForRegistrationAsync(_registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync([first]);
        IpdBabyRecord? added = null;
        _babies.Setup(b => b.AddAsync(It.IsAny<IpdBabyRecord>(), It.IsAny<CancellationToken>()))
            .Callback<IpdBabyRecord, CancellationToken>((b, _) => added = b);

        await CreateHandler().Handle(Create(), CancellationToken.None);

        added!.BabyOrder.Should().Be(2);
        _tenures.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Create_FlagOff_DoesNotTouchTheTenure()
    {
        await CreateHandler().Handle(Create(closeTenure: false), CancellationToken.None);

        _tenures.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Create_NineLiveBabies_ThrowsConflict()
    {
        _babies.Setup(b => b.ListForRegistrationAsync(_registration.Id, _appId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(LiveBabies(1, 2, 3, 4, 5, 6, 7, 8, 9));

        var act = () => CreateHandler().Handle(Create(), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*at most 9 baby records*");
        _babies.Verify(b => b.AddAsync(It.IsAny<IpdBabyRecord>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // DEF-IPDC-02: 9 babies added and then all deleted — the list of live babies is empty, so a new
    // baby must be accepted (it was refused with 409 because deleted rows counted).
    [Fact]
    public async Task Create_AllEarlierBabiesDeleted_IsAllowed_AndTakesNumberOne()
    {
        IpdBabyRecord? added = null;
        _babies.Setup(b => b.AddAsync(It.IsAny<IpdBabyRecord>(), It.IsAny<CancellationToken>()))
            .Callback<IpdBabyRecord, CancellationToken>((b, _) => added = b);

        await CreateHandler().Handle(Create(closeTenure: false), CancellationToken.None);

        added!.BabyOrder.Should().Be(1);
    }

    [Fact]
    public async Task Create_ReusesTheLowestFreeNumber_AndLiveBabiesKeepTheirs()
    {
        // Baby 2 was deleted: Babies 1 and 3 are live, so the new baby becomes Baby 2.
        _babies.Setup(b => b.ListForRegistrationAsync(_registration.Id, _appId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(LiveBabies(1, 3));
        IpdBabyRecord? added = null;
        _babies.Setup(b => b.AddAsync(It.IsAny<IpdBabyRecord>(), It.IsAny<CancellationToken>()))
            .Callback<IpdBabyRecord, CancellationToken>((b, _) => added = b);

        await CreateHandler().Handle(Create(), CancellationToken.None);

        added!.BabyOrder.Should().Be(2);
    }

    [Fact]
    public async Task Create_EightLiveBabiesWithNumberNineFree_TakesNine()
    {
        _babies.Setup(b => b.ListForRegistrationAsync(_registration.Id, _appId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(LiveBabies(1, 2, 3, 4, 5, 6, 7, 8));
        IpdBabyRecord? added = null;
        _babies.Setup(b => b.AddAsync(It.IsAny<IpdBabyRecord>(), It.IsAny<CancellationToken>()))
            .Callback<IpdBabyRecord, CancellationToken>((b, _) => added = b);

        await CreateHandler().Handle(Create(), CancellationToken.None);

        added!.BabyOrder.Should().Be(9);
    }

    // DEF-IPDC-09: babies of an admission in another clinic → 404 (was 200 []).
    [Fact]
    public async Task List_AdmissionNotInThisClinic_ThrowsNotFound_AndReadsNoBabies()
    {
        var access = new Mock<IApplicationAccessValidator>();
        access.Setup(a => a.CanAccess(_appId)).Returns(true);
        var registrations = new Mock<IIpdRegistrationRepository>();
        registrations.Setup(r => r.ExistsForClinicAsync(_registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var babies = new Mock<IIpdBabyRecordRepository>();

        var act = () => new GetIpdBabyRecordsHandler(babies.Object, new IpdAdmissionReadGuard(registrations.Object, access.Object))
            .Handle(new TenantCore.Application.Features.IpdBabies.Queries.GetIpdBabyRecordsQuery(_registration.Id, _appId), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        babies.VerifyNoOtherCalls();
    }

    private List<IpdBabyRecord> LiveBabies(params int[] orders) => orders
        .Select(o => IpdBabyRecord.Create(_appId, _registration.Id, _registration.PatientId, o, Gender.Male, Born, 2700, ModeOfBirth.Normal, null, true, _userId))
        .ToList();

    [Fact]
    public async Task Create_BirthTimeInTheFuture_FailsValidation()
    {
        var command = new CreateIpdBabyRecordCommand(_registration.Id, _appId, _userId,
            new CreateIpdBabyRecordRequest(Gender.Female, DateTime.UtcNow.AddHours(2), 3100, ModeOfBirth.Normal, null, true, true));

        var act = () => CreateHandler().Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<DomainValidationException>();
    }

    [Fact]
    public async Task Update_CertifiedBabyChangingWeight_ThrowsConflict()
    {
        var baby = IpdBabyRecord.Create(_appId, _registration.Id, _registration.PatientId, 1, Gender.Female, Born, 3100, ModeOfBirth.Normal, null, true, _userId);
        baby.IssueCertificate("BC-2026-0001", _userId);
        _babies.Setup(b => b.GetForRegistrationAsync(baby.Id, _registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(baby);

        var act = () => new UpdateIpdBabyRecordHandler(_guard.Object, _babies.Object).Handle(
            new UpdateIpdBabyRecordCommand(_registration.Id, baby.Id, _appId, _userId,
                new UpdateIpdBabyRecordRequest(Gender.Female, Born, 3500, ModeOfBirth.Normal, null, true)),
            CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*void*");
    }

    [Fact]
    public async Task Delete_IsSoft_AndABabyOfAnotherAdmissionIsNotFound()
    {
        var baby = IpdBabyRecord.Create(_appId, _registration.Id, _registration.PatientId, 1, Gender.Female, Born, 3100, ModeOfBirth.Normal, null, true, _userId);
        _babies.Setup(b => b.GetForRegistrationAsync(baby.Id, _registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(baby);
        var handler = new DeleteIpdBabyRecordHandler(_guard.Object, _babies.Object);

        await handler.Handle(new DeleteIpdBabyRecordCommand(_registration.Id, baby.Id, _appId, _userId), CancellationToken.None);
        baby.IsDeleted.Should().BeTrue();
        _babies.Verify(b => b.Delete(It.IsAny<IpdBabyRecord>()), Times.Never);

        var act = () => handler.Handle(new DeleteIpdBabyRecordCommand(_registration.Id, Guid.NewGuid(), _appId, _userId), CancellationToken.None);
        await act.Should().ThrowAsync<NotFoundException>();
    }
}

public class BirthCertificateHandlerTests
{
    private readonly Mock<IIpdRegistrationRepository> _registrations = new();
    private readonly Mock<IIpdClinicalRecordRepository> _records = new();
    private readonly Mock<IIpdBabyRecordRepository> _babies = new();
    private readonly Mock<IClinicDocumentNumberCounterRepository> _counters = new();
    private readonly Mock<IDoctorProfileRepository> _doctors = new();
    private readonly Mock<IApplicationAccessValidator> _access = new();
    private readonly Guid _appId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();

    public BirthCertificateHandlerTests() => _access.Setup(a => a.CanAccess(It.IsAny<Guid>())).Returns(true);

    private IssueBirthCertificateHandler CreateIssueHandler() =>
        new(_registrations.Object, _records.Object, _babies.Object, _counters.Object, _doctors.Object, _access.Object);

    private (IpdRegistration Registration, IpdBabyRecord Baby) Arrange(
        IpdStatus status = IpdStatus.Admitted, ModeOfBirth mode = ModeOfBirth.Normal, int? recordedAge = 27, DateOnly? dob = null)
    {
        var registration = NewRegistration(_appId, NewPatient(_appId, dob), status);
        var baby = IpdBabyRecord.Create(_appId, registration.Id, registration.PatientId, 1, Gender.Male,
            registration.AdmissionDate, 3200, mode, "123456", true, _userId);
        _registrations.Setup(r => r.GetForClinicAsync(registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(registration);
        _babies.Setup(b => b.GetForRegistrationAsync(baby.Id, registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(baby);
        _babies.Setup(b => b.ListForRegistrationAsync(registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync([baby]);

        IpdClinicalRecord? record = null;
        if (recordedAge is not null)
        {
            record = NewRecord(registration);
            typeof(IpdClinicalRecord).GetProperty(nameof(IpdClinicalRecord.PatientAgeYears))!.SetValue(record, recordedAge);
        }
        _records.Setup(r => r.GetByRegistrationAsync(registration.Id, _appId, false, It.IsAny<CancellationToken>())).ReturnsAsync(record);
        _counters.Setup(c => c.NextAsync(_appId, ClinicDocumentType.BirthCertificate, It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(7);
        return (registration, baby);
    }

    [Fact]
    public async Task FirstIssue_TakesTheNextNumberForThisYear_InTheD7Format()
    {
        var (registration, baby) = Arrange();

        var dto = await CreateIssueHandler().Handle(new IssueBirthCertificateCommand(registration.Id, baby.Id, _appId, _userId), CancellationToken.None);

        dto.CertificateNumber.Should().Be($"BC-{DateTime.Now.Year}-0007");
        dto.MotherName.Should().Be("Sita Devi");
        dto.MotherAgeYears.Should().Be(27);
        dto.WeightGrams.Should().Be(3200);
        baby.CertificateNumber.Should().Be(dto.CertificateNumber);
        _babies.Verify(b => b.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Reprint_ReturnsTheSameCertificate_AndDoesNotAdvanceTheCounter()
    {
        var (registration, baby) = Arrange();
        baby.IssueCertificate("BC-2026-0003", _userId);

        var dto = await CreateIssueHandler().Handle(new IssueBirthCertificateCommand(registration.Id, baby.Id, _appId, _userId), CancellationToken.None);

        dto.CertificateNumber.Should().Be("BC-2026-0003");
        _counters.VerifyNoOtherCalls();
        _babies.Verify(b => b.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task StillBirth_IsRefused_WithoutConsumingANumber()
    {
        var (registration, baby) = Arrange(mode: ModeOfBirth.StillBirth);

        var act = () => CreateIssueHandler().Handle(new IssueBirthCertificateCommand(registration.Id, baby.Id, _appId, _userId), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*still birth*");
        _counters.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task MotherAgeUnknown_IsRefused_WithoutConsumingANumber()
    {
        var (registration, baby) = Arrange(recordedAge: null, dob: null);

        var act = () => CreateIssueHandler().Handle(new IssueBirthCertificateCommand(registration.Id, baby.Id, _appId, _userId), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*age*");
        _counters.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task MotherAge_FallsBackToTheDateOfBirth()
    {
        var (registration, baby) = Arrange(recordedAge: null, dob: DateOnly.FromDateTime(DateTime.Today).AddYears(-31));

        var dto = await CreateIssueHandler().Handle(new IssueBirthCertificateCommand(registration.Id, baby.Id, _appId, _userId), CancellationToken.None);

        dto.MotherAgeYears.Should().Be(31);
    }

    [Fact]
    public async Task CancelledAdmission_IsRefused()
    {
        var (registration, baby) = Arrange(status: IpdStatus.Cancelled);

        var act = () => CreateIssueHandler().Handle(new IssueBirthCertificateCommand(registration.Id, baby.Id, _appId, _userId), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*cancelled*");
    }

    [Fact]
    public async Task AdmissionOfAnotherClinic_IsNotFound()
    {
        _registrations.Setup(r => r.GetForClinicAsync(It.IsAny<Guid>(), _appId, It.IsAny<CancellationToken>())).ReturnsAsync((IpdRegistration?)null);

        var act = () => CreateIssueHandler().Handle(new IssueBirthCertificateCommand(Guid.NewGuid(), Guid.NewGuid(), _appId, _userId), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Void_ClearsTheNumber_SoTheNextIssueGetsANewOne()
    {
        var (registration, baby) = Arrange();
        baby.IssueCertificate("BC-2026-0003", _userId);

        await new VoidBirthCertificateHandler(_registrations.Object, _babies.Object, _access.Object).Handle(
            new VoidBirthCertificateCommand(registration.Id, baby.Id, _appId, _userId, "Wrong sex recorded"), CancellationToken.None);
        baby.HasCertificate.Should().BeFalse();
        baby.VoidedCertificateNumber.Should().Be("BC-2026-0003");

        var dto = await CreateIssueHandler().Handle(new IssueBirthCertificateCommand(registration.Id, baby.Id, _appId, _userId), CancellationToken.None);
        dto.CertificateNumber.Should().Be($"BC-{DateTime.Now.Year}-0007");
    }

    [Fact]
    public void VoidLogContext_NeverContainsTheReason()
        => new VoidBirthCertificateCommand(Guid.NewGuid(), Guid.NewGuid(), _appId, _userId, "Mother Sita said wrong name")
            .ActionLogContext.Should().NotContain("Sita");
}
