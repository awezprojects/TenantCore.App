using FluentAssertions;
using Moq;
using TenantCore.Application.Features.IpdClinicalRecords.Commands;
using TenantCore.Application.Features.IpdClinicalRecords.Handlers;
using TenantCore.Application.Features.IpdClinicalRecords.Services;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Exceptions;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Enums;
using static TenantCore.Application.Tests.Features.IpdClinicalRecords.IpdClinicalTestData;

namespace TenantCore.Application.Tests.Features.IpdClinicalRecords.Handlers;

public class FinalizeIpdClinicalRecordHandlerTests
{
    private readonly Mock<IIpdClinicalWriteGuard> _guard = new();
    private readonly Mock<IIpdClinicalRecordRepository> _records = new();
    private readonly Mock<IClinicStaffNameResolver> _names = new();
    private readonly Guid _appId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();
    private const string RowVersion = "AQIDBAUGBwg=";

    public FinalizeIpdClinicalRecordHandlerTests() =>
        _names.Setup(n => n.GetDisplayNameAsync(_appId, _userId, It.IsAny<CancellationToken>())).ReturnsAsync("Dr. Mehta");

    private FinalizeIpdClinicalRecordHandler CreateHandler() => new(_guard.Object, _records.Object, _names.Object);

    private (IpdRegistration Registration, IpdClinicalRecord Record) ArrangeWithRecord(IpdStatus status, bool withDiagnosis = true)
    {
        var registration = NewRegistration(_appId, status: status);
        var record = withDiagnosis
            ? NewRecord(registration, (HistoryItemType.Diagnosis, "Pre-eclampsia"))
            : NewRecord(registration, (HistoryItemType.FamilyHistory, "Not Significant"));
        _guard.Setup(g => g.EnsureWritableAsync(registration.Id, _appId, IpdClinicalWriteKind.Record, It.IsAny<CancellationToken>()))
            .ReturnsAsync(registration);
        _records.Setup(r => r.GetByRegistrationAsync(registration.Id, _appId, true, It.IsAny<CancellationToken>())).ReturnsAsync(record);
        return (registration, record);
    }

    [Fact]
    public async Task Discharged_WithDiagnosis_FinalizesWithServerResolvedName()
    {
        var (registration, record) = ArrangeWithRecord(IpdStatus.Discharged);

        var dto = await CreateHandler().Handle(new FinalizeIpdClinicalRecordCommand(registration.Id, _appId, _userId, RowVersion), CancellationToken.None);

        dto.Status.Should().Be(IpdClinicalRecordStatus.Finalized);
        record.FinalizedByUserId.Should().Be(_userId);
        record.FinalizedByName.Should().Be("Dr. Mehta");
        _records.Verify(r => r.SetExpectedRowVersion(record, It.IsAny<byte[]>()), Times.Once);
        _records.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task StillAdmitted_ThrowsConflict()
    {
        var (registration, _) = ArrangeWithRecord(IpdStatus.Admitted);

        var act = () => CreateHandler().Handle(new FinalizeIpdClinicalRecordCommand(registration.Id, _appId, _userId, RowVersion), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
        _records.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task NoDiagnosis_ThrowsConflict()
    {
        var (registration, _) = ArrangeWithRecord(IpdStatus.Discharged, withDiagnosis: false);

        var act = () => CreateHandler().Handle(new FinalizeIpdClinicalRecordCommand(registration.Id, _appId, _userId, RowVersion), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*diagnosis*");
    }

    [Fact]
    public async Task NoSavedRecord_ThrowsNotFound()
    {
        var registration = NewRegistration(_appId, status: IpdStatus.Discharged);
        _guard.Setup(g => g.EnsureWritableAsync(registration.Id, _appId, IpdClinicalWriteKind.Record, It.IsAny<CancellationToken>()))
            .ReturnsAsync(registration);
        _records.Setup(r => r.GetByRegistrationAsync(registration.Id, _appId, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IpdClinicalRecord?)null);

        var act = () => CreateHandler().Handle(new FinalizeIpdClinicalRecordCommand(registration.Id, _appId, _userId, RowVersion), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }
}

public class AddIpdClinicalRecordAddendumHandlerTests
{
    private readonly Mock<IIpdClinicalWriteGuard> _guard = new();
    private readonly Mock<IIpdClinicalRecordRepository> _records = new();
    private readonly Mock<IClinicStaffNameResolver> _names = new();
    private readonly Guid _appId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();

    public AddIpdClinicalRecordAddendumHandlerTests() =>
        _names.Setup(n => n.GetDisplayNameAsync(_appId, _userId, It.IsAny<CancellationToken>())).ReturnsAsync("Dr. Mehta");

    private AddIpdClinicalRecordAddendumHandler CreateHandler() => new(_guard.Object, _records.Object, _names.Object);

    private IpdRegistration Arrange(IpdClinicalRecord? record, IpdRegistration registration)
    {
        _guard.Setup(g => g.EnsureWritableAsync(registration.Id, _appId, IpdClinicalWriteKind.Record, It.IsAny<CancellationToken>()))
            .ReturnsAsync(registration);
        _records.Setup(r => r.GetByRegistrationAsync(registration.Id, _appId, true, It.IsAny<CancellationToken>())).ReturnsAsync(record);
        return registration;
    }

    [Fact]
    public async Task FinalizedRecord_AppendsAddendumWithResolvedAuthor()
    {
        var registration = NewRegistration(_appId, status: IpdStatus.Discharged);
        var record = Finalized(registration);
        Arrange(record, registration);

        var dto = await CreateHandler().Handle(new AddIpdClinicalRecordAddendumCommand(registration.Id, _appId, _userId, "Hb 11.2 reported"), CancellationToken.None);

        dto.Text.Should().Be("Hb 11.2 reported");
        dto.AddedByName.Should().Be("Dr. Mehta");
        record.Addenda.Should().ContainSingle(a => a.ApplicationId == _appId);
        _records.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DraftRecord_ThrowsConflict()
    {
        var registration = NewRegistration(_appId);
        Arrange(NewRecord(registration), registration);

        var act = () => CreateHandler().Handle(new AddIpdClinicalRecordAddendumCommand(registration.Id, _appId, _userId, "Note"), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
        _records.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task NoRecord_ThrowsNotFound()
    {
        var registration = NewRegistration(_appId);
        Arrange(null, registration);

        var act = () => CreateHandler().Handle(new AddIpdClinicalRecordAddendumCommand(registration.Id, _appId, _userId, "Note"), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public void ActionLogContext_NeverContainsTheAddendumText()
    {
        var command = new AddIpdClinicalRecordAddendumCommand(Guid.NewGuid(), _appId, _userId, "Patient-identifying text");

        command.ActionLogContext.Should().NotContain("Patient-identifying text");
    }
}
