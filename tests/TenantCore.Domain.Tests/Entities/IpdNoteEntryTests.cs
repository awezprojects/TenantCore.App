using FluentAssertions;
using TenantCore.Domain.Entities;
using TenantCore.Shared.Enums;

namespace TenantCore.Domain.Tests.Entities;

public class IpdNoteEntryTests
{
    private static readonly Guid AppId = Guid.NewGuid();
    private static readonly Guid RegistrationId = Guid.NewGuid();
    private static readonly DateTime RecordedAt = new(2026, 11, 20, 8, 30, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_SetsTheSharedEntryFields()
    {
        var userId = Guid.NewGuid();

        var note = IpdNursingNote.Create(AppId, RegistrationId, RecordedAt, userId, "Sr. Mary", "  Sr. Mary  ", "  Catheter removed  ");

        note.Id.Should().NotBeEmpty();
        note.ApplicationId.Should().Be(AppId);
        note.IpdRegistrationId.Should().Be(RegistrationId);
        note.RecordedAt.Should().Be(RecordedAt);
        note.RecordedByUserId.Should().Be(userId);
        note.RecordedByName.Should().Be("Sr. Mary");
        note.CreatedBy.Should().Be(userId.ToString());
        note.SisterName.Should().Be("Sr. Mary");
        note.Note.Should().Be("Catheter removed");
        note.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public void Update_ChangesFieldsAndRecordsTheEditor()
    {
        var note = IpdNursingNote.Create(AppId, RegistrationId, RecordedAt, Guid.NewGuid(), "Sr. Mary", "Sr. Mary", "First");
        var editor = Guid.NewGuid();

        note.Update(RecordedAt.AddHours(1), editor, "Sr. Anita", "Second");

        note.RecordedAt.Should().Be(RecordedAt.AddHours(1));
        note.SisterName.Should().Be("Sr. Anita");
        note.Note.Should().Be("Second");
        note.UpdatedBy.Should().Be(editor.ToString());
        note.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public void MarkDeleted_IsSoftAndIdempotent()
    {
        var entry = IpdTemperatureEntry.Create(AppId, RegistrationId, RecordedAt, Guid.NewGuid(), "x", "Sr. Mary", 99.1m);
        var deleter = Guid.NewGuid();

        entry.MarkDeleted(deleter);
        var firstDeletedAt = entry.DeletedAt;
        entry.MarkDeleted(Guid.NewGuid());

        entry.IsDeleted.Should().BeTrue();
        entry.DeletedByUserId.Should().Be(deleter);
        entry.DeletedAt.Should().Be(firstDeletedAt);
        entry.TemperatureF.Should().Be(99.1m);   // data kept
    }

    [Fact]
    public void EditingADeletedEntry_Throws()
    {
        var entry = IpdMonitoringEntry.Create(AppId, RegistrationId, RecordedAt, Guid.NewGuid(), "x", "Sr. Mary",
            120, 80, 88, null, null, 98, null);
        entry.MarkDeleted(Guid.NewGuid());

        var act = () => entry.Update(RecordedAt, Guid.NewGuid(), "Sr. Mary", 110, 70, 80, null, null, 97, null);

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void ProgressNote_ItemsCarryTheNotesApplicationId_D12()
    {
        var note = IpdClinicalNote.Create(AppId, RegistrationId, RecordedAt, Guid.NewGuid(), "Dr. Rao",
            "Dr. Rao", "Fair", 98.6m, 88, 120, 80, 98, "S1S2 normal", "Clear",
            [(HistoryItemType.PerAbdomen, "Uterus term size"), (HistoryItemType.PresentingComplaint, "Labour pains")]);

        note.Items.Should().HaveCount(2);
        note.Items.Should().OnlyContain(i => i.ApplicationId == AppId && i.IpdClinicalNoteId == note.Id);
    }

    [Fact]
    public void ProgressNote_Update_ReplacesItems()
    {
        var note = IpdClinicalNote.Create(AppId, RegistrationId, RecordedAt, Guid.NewGuid(), "Dr. Rao",
            "Dr. Rao", null, null, null, null, null, null, null, null, [(HistoryItemType.PerVaginum, "Os 2 cm")]);

        note.Update(RecordedAt, Guid.NewGuid(), "Dr. Rao", null, null, null, null, null, null, null, null,
            [(HistoryItemType.PerVaginum, "Os 4 cm")]);

        note.Items.Should().ContainSingle().Which.Value.Should().Be("Os 4 cm");
    }

    [Theory]
    [InlineData(HistoryItemType.Diagnosis)]
    [InlineData(HistoryItemType.Sister)]
    public void ProgressNote_ListNotOnANote_Throws(HistoryItemType section)
    {
        var act = () => IpdClinicalNote.Create(AppId, RegistrationId, RecordedAt, Guid.NewGuid(), "Dr. Rao",
            "Dr. Rao", null, null, null, null, null, null, null, null, [(section, "Value")]);

        act.Should().Throw<InvalidOperationException>();
    }
}
