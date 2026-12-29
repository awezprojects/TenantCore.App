using FluentAssertions;
using Moq;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdClinicalRecords.Services;
using TenantCore.Application.Features.IpdNotes.Commands;
using TenantCore.Application.Features.IpdNotes.Handlers;
using TenantCore.Application.Features.IpdNotes.Queries;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Exceptions;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Shared.Enums;
using static TenantCore.Application.Tests.Features.IpdClinicalRecords.IpdClinicalTestData;

namespace TenantCore.Application.Tests.Features.IpdNotes;

/// <summary>Create / update / delete / list behaviour of the Phase 1b note handlers.</summary>
public class IpdNoteHandlerTests
{
    private readonly Mock<IIpdClinicalWriteGuard> _guard = new();
    private readonly Mock<IClinicStaffNameResolver> _names = new();
    private readonly Mock<IApplicationAccessValidator> _access = new();
    private readonly Mock<IIpdRegistrationRepository> _registrations = new();
    private readonly Guid _appId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly IpdRegistration _registration;

    // The real read guard over mocked repositories, so the list tests exercise the 401/404 checks.
    private IpdAdmissionReadGuard ReadGuard => new(_registrations.Object, _access.Object);

    public IpdNoteHandlerTests()
    {
        _registration = NewRegistration(_appId);
        _registrations.Setup(r => r.ExistsForClinicAsync(_registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        // Admitted two days ago, so "30 minutes after admission" is a real time inside the stay.
        typeof(IpdRegistration).GetProperty(nameof(IpdRegistration.AdmissionDate))!
            .SetValue(_registration, DateTime.UtcNow.AddDays(-2));
        _guard.Setup(g => g.EnsureWritableAsync(_registration.Id, _appId, IpdClinicalWriteKind.Note, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_registration);
        _names.Setup(n => n.GetDisplayNameAsync(_appId, _userId, It.IsAny<CancellationToken>())).ReturnsAsync("Sr. Mary Joseph");
        _access.Setup(a => a.CanAccess(It.IsAny<Guid>())).Returns(true);
    }

    private DateTime DuringStay => _registration.AdmissionDate.AddMinutes(30);

    // ── Create ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateNursingNote_PersistsWithTenantAdmissionAndServerResolvedAuthor()
    {
        var repo = new Mock<IIpdEntryRepository<IpdNursingNote>>();
        IpdNursingNote? added = null;
        repo.Setup(r => r.AddAsync(It.IsAny<IpdNursingNote>(), It.IsAny<CancellationToken>()))
            .Callback<IpdNursingNote, CancellationToken>((e, _) => added = e);

        var dto = await new CreateIpdNursingNoteHandler(_guard.Object, repo.Object, _names.Object).Handle(
            new CreateIpdNursingNoteCommand(_registration.Id, _appId, _userId, new SaveIpdNursingNoteRequest(DuringStay, "Sr. Mary", "Catheter removed")),
            CancellationToken.None);

        added!.ApplicationId.Should().Be(_appId);
        added.IpdRegistrationId.Should().Be(_registration.Id);
        added.RecordedByUserId.Should().Be(_userId);
        added.RecordedByName.Should().Be("Sr. Mary Joseph");
        dto.Note.Should().Be("Catheter removed");
        repo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateClinicalNote_ItemsCarryTheTenant_D12()
    {
        var repo = new Mock<IIpdEntryRepository<IpdClinicalNote>>();
        IpdClinicalNote? added = null;
        repo.Setup(r => r.AddAsync(It.IsAny<IpdClinicalNote>(), It.IsAny<CancellationToken>()))
            .Callback<IpdClinicalNote, CancellationToken>((e, _) => added = e);
        var request = new SaveIpdClinicalNoteRequest(DuringStay, "Dr. Rao", "Fair", 98.6m, 88, 120, 80, 98, null, null,
            [new SaveIpdNoteItem(HistoryItemType.PerAbdomen, "Uterus term size")]);

        var dto = await new CreateIpdClinicalNoteHandler(_guard.Object, repo.Object, _names.Object).Handle(
            new CreateIpdClinicalNoteCommand(_registration.Id, _appId, _userId, request), CancellationToken.None);

        added!.Items.Should().ContainSingle(i => i.ApplicationId == _appId);
        dto.Items.Should().ContainSingle(i => i.Value == "Uterus term size");
        dto.BpSystolic.Should().Be(120);
    }

    [Fact]
    public async Task CreateTemperature_TimeOutsideTheStay_FailsBeforeSaving()
    {
        var repo = new Mock<IIpdEntryRepository<IpdTemperatureEntry>>();

        var act = () => new CreateIpdTemperatureEntryHandler(_guard.Object, repo.Object, _names.Object).Handle(
            new CreateIpdTemperatureEntryCommand(_registration.Id, _appId, _userId,
                new SaveIpdTemperatureEntryRequest(_registration.AdmissionDate.AddDays(-3), "Sr. Mary", 99m)),
            CancellationToken.None);

        await act.Should().ThrowAsync<DomainValidationException>();
        repo.Verify(r => r.AddAsync(It.IsAny<IpdTemperatureEntry>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateMonitoring_GuardRejects_NothingIsSaved()
    {
        var repo = new Mock<IIpdEntryRepository<IpdMonitoringEntry>>();
        var id = Guid.NewGuid();
        _guard.Setup(g => g.EnsureWritableAsync(id, _appId, IpdClinicalWriteKind.Note, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException(IpdClinicalWriteGuard.FinalizedMessage));

        var act = () => new CreateIpdMonitoringEntryHandler(_guard.Object, repo.Object, _names.Object).Handle(
            new CreateIpdMonitoringEntryCommand(id, _appId, _userId,
                new SaveIpdMonitoringEntryRequest(DuringStay, "Sr. Mary", 120, 80, null, null, null, null, null)),
            CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
        repo.VerifyNoOtherCalls();
    }

    // ── Update ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateNursingNote_EditsTheTrackedEntry()
    {
        var entry = IpdNursingNote.Create(_appId, _registration.Id, DuringStay, Guid.NewGuid(), "x", "Sr. Mary", "Old");
        var repo = new Mock<IIpdEntryRepository<IpdNursingNote>>();
        repo.Setup(r => r.GetForRegistrationAsync(entry.Id, _registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(entry);

        var dto = await new UpdateIpdNursingNoteHandler(_guard.Object, repo.Object).Handle(
            new UpdateIpdNursingNoteCommand(_registration.Id, entry.Id, _appId, _userId, new SaveIpdNursingNoteRequest(DuringStay, "Sr. Anita", "New")),
            CancellationToken.None);

        dto.Note.Should().Be("New");
        entry.UpdatedBy.Should().Be(_userId.ToString());
        repo.Verify(r => r.Update(It.IsAny<IpdNursingNote>()), Times.Never);   // tracked: no Update()
        repo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateTemperature_EntryOfAnotherAdmissionOrClinic_ThrowsNotFound()
    {
        var repo = new Mock<IIpdEntryRepository<IpdTemperatureEntry>>();
        repo.Setup(r => r.GetForRegistrationAsync(It.IsAny<Guid>(), _registration.Id, _appId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IpdTemperatureEntry?)null);

        var act = () => new UpdateIpdTemperatureEntryHandler(_guard.Object, repo.Object).Handle(
            new UpdateIpdTemperatureEntryCommand(_registration.Id, Guid.NewGuid(), _appId, _userId,
                new SaveIpdTemperatureEntryRequest(DuringStay, "Sr. Mary", 99m)),
            CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        repo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    // ── Delete ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteMonitoring_IsSoft()
    {
        var entry = IpdMonitoringEntry.Create(_appId, _registration.Id, DuringStay, Guid.NewGuid(), "x", "Sr. Mary",
            120, 80, 88, null, null, 98, null);
        var repo = new Mock<IIpdEntryRepository<IpdMonitoringEntry>>();
        repo.Setup(r => r.GetForRegistrationAsync(entry.Id, _registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(entry);

        await new DeleteIpdMonitoringEntryHandler(_guard.Object, repo.Object).Handle(
            new DeleteIpdMonitoringEntryCommand(_registration.Id, entry.Id, _appId, _userId), CancellationToken.None);

        entry.IsDeleted.Should().BeTrue();
        entry.DeletedByUserId.Should().Be(_userId);
        repo.Verify(r => r.Delete(It.IsAny<IpdMonitoringEntry>()), Times.Never);   // never a hard delete
        repo.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteClinicalNote_NotFound_Throws()
    {
        var repo = new Mock<IIpdEntryRepository<IpdClinicalNote>>();
        repo.Setup(r => r.GetForRegistrationAsync(It.IsAny<Guid>(), _registration.Id, _appId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IpdClinicalNote?)null);

        var act = () => new DeleteIpdClinicalNoteHandler(_guard.Object, repo.Object).Handle(
            new DeleteIpdClinicalNoteCommand(_registration.Id, Guid.NewGuid(), _appId, _userId), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    // ── List ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task ListTemperature_MapsTheTenantFilteredRows()
    {
        var entry = IpdTemperatureEntry.Create(_appId, _registration.Id, DuringStay, Guid.NewGuid(), "Sr. Mary", "Sr. Mary", 100.4m);
        var repo = new Mock<IIpdEntryRepository<IpdTemperatureEntry>>();
        repo.Setup(r => r.ListForRegistrationAsync(_registration.Id, _appId, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync([entry]);

        var rows = await new GetIpdTemperatureEntriesHandler(repo.Object, ReadGuard).Handle(
            new GetIpdTemperatureEntriesQuery(_registration.Id, _appId), CancellationToken.None);

        rows.Should().ContainSingle().Which.TemperatureF.Should().Be(100.4m);
    }

    [Fact]
    public async Task List_NoAccessToClinic_ThrowsUnauthorized()
    {
        _access.Setup(a => a.CanAccess(_appId)).Returns(false);
        var repo = new Mock<IIpdEntryRepository<IpdNursingNote>>();

        var act = () => new GetIpdNursingNotesHandler(repo.Object, ReadGuard).Handle(
            new GetIpdNursingNotesQuery(_registration.Id, _appId), CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
        repo.VerifyNoOtherCalls();
    }

    // DEF-IPDC-09: an admission id from another clinic (or one that doesn't exist) used to return
    // 200 with an empty list. It must be 404, like the single-item reads, and read no entries.
    [Fact]
    public async Task List_AdmissionNotInThisClinic_ThrowsNotFound_AndReadsNoEntries()
    {
        var otherClinicAdmission = Guid.NewGuid();
        _registrations.Setup(r => r.ExistsForClinicAsync(otherClinicAdmission, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var repo = new Mock<IIpdEntryRepository<IpdNursingNote>>();

        var act = () => new GetIpdNursingNotesHandler(repo.Object, ReadGuard).Handle(
            new GetIpdNursingNotesQuery(otherClinicAdmission, _appId), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        repo.VerifyNoOtherCalls();
    }

    [Fact]
    public void LogContexts_CarryIdentifiersOnly()
    {
        var noteId = Guid.NewGuid();
        var update = new UpdateIpdNursingNoteCommand(_registration.Id, noteId, _appId, _userId,
            new SaveIpdNursingNoteRequest(DuringStay, "Sr. Mary", "Patient Sita Devi complained of pain"));

        update.ActionLogContext.Should().Be($"ipdRegistrationId={_registration.Id}; noteType=nursing; noteId={noteId}");
        update.ActionLogContext.Should().NotContain("Sita").And.NotContain("Mary");
    }
}
