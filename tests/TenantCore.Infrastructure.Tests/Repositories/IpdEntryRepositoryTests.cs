using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TenantCore.Domain.Entities;
using TenantCore.Infrastructure.Persistence;
using TenantCore.Infrastructure.Repositories;
using TenantCore.Shared.Enums;

namespace TenantCore.Infrastructure.Tests.Repositories;

/// <summary>
/// ipd-clinical-flow D2/D6/D12: the generic entry repository filters every read by admission AND
/// clinic, hides soft-deleted rows, and (for progress notes) persists replaced child items.
/// </summary>
public class IpdEntryRepositoryTests : IDisposable
{
    private readonly string _dbName = Guid.NewGuid().ToString();
    private readonly Guid _appId = Guid.NewGuid();
    private readonly Guid _registrationId = Guid.NewGuid();
    private static readonly DateTime T0 = new(2026, 11, 20, 6, 0, 0, DateTimeKind.Utc);
    private readonly List<ClinicDbContext> _contexts = [];

    private ClinicDbContext NewContext()
    {
        var context = new ClinicDbContext(new DbContextOptionsBuilder<ClinicDbContext>().UseInMemoryDatabase(_dbName).Options);
        _contexts.Add(context);
        return context;
    }

    public void Dispose()
    {
        foreach (var c in _contexts) c.Dispose();
    }

    private IpdTemperatureEntry Temp(Guid appId, Guid registrationId, int hour, decimal value) =>
        IpdTemperatureEntry.Create(appId, registrationId, T0.AddHours(hour), Guid.NewGuid(), "Sr. Mary", "Sr. Mary", value);

    private async Task SeedAsync(params IpdTemperatureEntry[] entries)
    {
        var context = NewContext();
        context.IpdTemperatureEntries.AddRange(entries);
        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task List_ReturnsOnlyThisAdmissionAndClinic_OrderedByTime_ExcludingDeleted()
    {
        var deleted = Temp(_appId, _registrationId, 3, 101m);
        deleted.MarkDeleted(Guid.NewGuid());
        await SeedAsync(
            Temp(_appId, _registrationId, 2, 99.5m),
            Temp(_appId, _registrationId, 1, 98.6m),
            deleted,
            Temp(_appId, Guid.NewGuid(), 1, 97m),          // another admission
            Temp(Guid.NewGuid(), _registrationId, 1, 96m)); // another clinic (same id, defensive)

        var rows = await new IpdEntryRepository<IpdTemperatureEntry>(NewContext()).ListForRegistrationAsync(_registrationId, _appId);

        rows.Select(r => r.TemperatureF).Should().Equal(98.6m, 99.5m);
    }

    [Fact]
    public async Task List_AppliesTheOptionalWindow()
    {
        await SeedAsync(Temp(_appId, _registrationId, 1, 98m), Temp(_appId, _registrationId, 5, 99m), Temp(_appId, _registrationId, 9, 100m));

        var rows = await new IpdEntryRepository<IpdTemperatureEntry>(NewContext())
            .ListForRegistrationAsync(_registrationId, _appId, T0.AddHours(2), T0.AddHours(9));

        rows.Should().ContainSingle().Which.TemperatureF.Should().Be(99m);
    }

    [Fact]
    public async Task GetForRegistration_ThroughAnotherAdmissionOrClinic_ReturnsNull()
    {
        var entry = Temp(_appId, _registrationId, 1, 98m);
        await SeedAsync(entry);
        var repository = new IpdEntryRepository<IpdTemperatureEntry>(NewContext());

        (await repository.GetForRegistrationAsync(entry.Id, _registrationId, _appId)).Should().NotBeNull();
        (await repository.GetForRegistrationAsync(entry.Id, Guid.NewGuid(), _appId)).Should().BeNull();
        (await repository.GetForRegistrationAsync(entry.Id, _registrationId, Guid.NewGuid())).Should().BeNull();
    }

    [Fact]
    public async Task GetForRegistration_DeletedEntry_ReturnsNull()
    {
        var entry = Temp(_appId, _registrationId, 1, 98m);
        entry.MarkDeleted(Guid.NewGuid());
        await SeedAsync(entry);

        (await new IpdEntryRepository<IpdTemperatureEntry>(NewContext()).GetForRegistrationAsync(entry.Id, _registrationId, _appId))
            .Should().BeNull();
    }

    [Fact]
    public async Task ProgressNote_UpdatingTheTrackedNote_ReplacesItemsAllWithTheClinicsApplicationId()
    {
        var note = IpdClinicalNote.Create(_appId, _registrationId, T0, Guid.NewGuid(), "Dr. Rao", "Dr. Rao",
            null, null, null, null, null, null, null, null, [(HistoryItemType.PerVaginum, "Os 2 cm")]);
        var seed = NewContext();
        seed.IpdClinicalNotes.Add(note);
        await seed.SaveChangesAsync();

        var writeRepository = new IpdClinicalNoteRepository(NewContext());
        var tracked = await writeRepository.GetForRegistrationAsync(note.Id, _registrationId, _appId);
        tracked!.Update(T0, Guid.NewGuid(), "Dr. Rao", null, null, null, null, null, null, null, null,
            [(HistoryItemType.PerVaginum, "Os 4 cm"), (HistoryItemType.BabyDetail, "Baby cried immediately")]);
        await writeRepository.SaveChangesAsync();

        var items = await NewContext().IpdClinicalNoteItems.AsNoTracking().ToListAsync();
        items.Select(i => i.Value).Should().BeEquivalentTo(["Os 4 cm", "Baby cried immediately"]);
        items.Should().OnlyContain(i => i.ApplicationId == _appId);

        var listed = await new IpdClinicalNoteRepository(NewContext()).ListForRegistrationAsync(_registrationId, _appId);
        listed.Should().ContainSingle().Which.Items.Should().HaveCount(2);
    }
}
