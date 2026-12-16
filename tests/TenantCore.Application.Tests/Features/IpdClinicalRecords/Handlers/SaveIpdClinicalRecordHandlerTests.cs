using FluentAssertions;
using Moq;
using TenantCore.Application.Features.IpdClinicalRecords.Commands;
using TenantCore.Application.Features.IpdClinicalRecords.Handlers;
using TenantCore.Application.Features.IpdClinicalRecords.Services;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Exceptions;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Shared.Enums;
using static TenantCore.Application.Tests.Features.IpdClinicalRecords.IpdClinicalTestData;

namespace TenantCore.Application.Tests.Features.IpdClinicalRecords.Handlers;

public class SaveIpdClinicalRecordHandlerTests
{
    private readonly Mock<IIpdClinicalWriteGuard> _guard = new();
    private readonly Mock<IIpdClinicalRecordRepository> _records = new();
    private readonly Guid _appId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();

    private SaveIpdClinicalRecordHandler CreateHandler() => new(_guard.Object, _records.Object);

    private IpdRegistration ArrangeRegistration(IpdStatus status = IpdStatus.Admitted)
    {
        var registration = NewRegistration(_appId, status: status);
        _guard.Setup(g => g.EnsureWritableAsync(registration.Id, _appId, IpdClinicalWriteKind.Record, It.IsAny<CancellationToken>()))
            .ReturnsAsync(registration);
        return registration;
    }

    private static SaveIpdClinicalRecordRequest Request(string? rowVersion = null, params SaveIpdClinicalRecordItem[] items) => new(
        PatientAgeYears: 29, RelativeName: "Ramesh", RelativeRelation: "Husband",
        Lmp: new DateOnly(2026, 2, 10), EddByLmp: null, EddByUsg: null,
        MenstrualHistory: "3-4 days / 30 days / regular", PostNatalPeriod: null, DischargeType: "Discharged, improved",
        PlannedDischargeAt: null, Items: items, RowVersion: rowVersion);

    private SaveIpdClinicalRecordCommand Command(IpdRegistration registration, SaveIpdClinicalRecordRequest request) =>
        new(registration.Id, _appId, _userId, request);

    [Fact]
    public async Task FirstSave_CreatesRecordWithTenantPatientAndDoctorFromTheAdmission()
    {
        var registration = ArrangeRegistration();
        _records.Setup(r => r.GetByRegistrationAsync(registration.Id, _appId, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IpdClinicalRecord?)null);
        IpdClinicalRecord? added = null;
        _records.Setup(r => r.AddAsync(It.IsAny<IpdClinicalRecord>(), It.IsAny<CancellationToken>()))
            .Callback<IpdClinicalRecord, CancellationToken>((r, _) => added = r);

        var dto = await CreateHandler().Handle(
            Command(registration, Request(null, new SaveIpdClinicalRecordItem(HistoryItemType.Diagnosis, "Pre-eclampsia"))),
            CancellationToken.None);

        added.Should().NotBeNull();
        added!.ApplicationId.Should().Be(_appId);
        added.IpdRegistrationId.Should().Be(registration.Id);
        added.PatientId.Should().Be(registration.PatientId);
        added.DoctorUserId.Should().Be(registration.DoctorUserId);
        added.DoctorName.Should().Be(registration.DoctorName);
        added.CreatedBy.Should().Be(_userId.ToString());
        added.Items.Should().ContainSingle(i => i.Value == "Pre-eclampsia" && i.ApplicationId == _appId);
        added.EddByLmp.Should().Be(new DateOnly(2026, 2, 10).AddDays(280));
        dto.IsNew.Should().BeFalse();
        _records.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _records.Verify(r => r.SetExpectedRowVersion(It.IsAny<IpdClinicalRecord>(), It.IsAny<byte[]>()), Times.Never);
    }

    [Fact]
    public async Task LaterSave_ChecksRowVersionReplacesItemsAndDoesNotAdd()
    {
        var registration = ArrangeRegistration();
        var record = NewRecord(registration, (HistoryItemType.Diagnosis, "Old diagnosis"));
        _records.Setup(r => r.GetByRegistrationAsync(registration.Id, _appId, true, It.IsAny<CancellationToken>())).ReturnsAsync(record);
        var rowVersion = new byte[] { 9, 9, 9, 9, 9, 9, 9, 9 };

        await CreateHandler().Handle(
            Command(registration, Request(Convert.ToBase64String(rowVersion), new SaveIpdClinicalRecordItem(HistoryItemType.Diagnosis, "Pre-eclampsia"))),
            CancellationToken.None);

        _records.Verify(r => r.SetExpectedRowVersion(record, It.Is<byte[]>(b => b.SequenceEqual(rowVersion))), Times.Once);
        _records.Verify(r => r.AddAsync(It.IsAny<IpdClinicalRecord>(), It.IsAny<CancellationToken>()), Times.Never);
        record.Items.Should().ContainSingle().Which.Value.Should().Be("Pre-eclampsia");
        record.UpdatedBy.Should().Be(_userId.ToString());
        _records.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RecordAlreadyCreatedBySomeoneElse_NoRowVersion_ThrowsConflict()
    {
        var registration = ArrangeRegistration();
        _records.Setup(r => r.GetByRegistrationAsync(registration.Id, _appId, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(NewRecord(registration));

        var act = () => CreateHandler().Handle(Command(registration, Request(rowVersion: null)), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*already saved*");
        _records.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task FinalizedRecord_ThrowsConflict()
    {
        var registration = ArrangeRegistration(IpdStatus.Discharged);
        var record = Finalized(registration);
        _records.Setup(r => r.GetByRegistrationAsync(registration.Id, _appId, true, It.IsAny<CancellationToken>())).ReturnsAsync(record);

        var act = () => CreateHandler().Handle(Command(registration, Request("AQIDBAUGBwg=")), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*finalized*");
        _records.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GuardRejects_NothingIsLoadedOrSaved()
    {
        var id = Guid.NewGuid();
        _guard.Setup(g => g.EnsureWritableAsync(id, _appId, IpdClinicalWriteKind.Record, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException(nameof(IpdRegistration), id));

        var act = () => CreateHandler().Handle(new SaveIpdClinicalRecordCommand(id, _appId, _userId, Request()), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        _records.VerifyNoOtherCalls();
    }

    [Fact]
    public void ActionLogContext_HasIdentifiersAndCountsOnly()
    {
        var registrationId = Guid.NewGuid();
        var command = new SaveIpdClinicalRecordCommand(registrationId, _appId, _userId,
            Request(null, new SaveIpdClinicalRecordItem(HistoryItemType.Diagnosis, "Pre-eclampsia")));

        command.ActionLogContext.Should().Be($"ipdRegistrationId={registrationId}; itemCount=1");
        command.ActionLogContext.Should().NotContain("Pre-eclampsia").And.NotContain("Ramesh");
    }
}
