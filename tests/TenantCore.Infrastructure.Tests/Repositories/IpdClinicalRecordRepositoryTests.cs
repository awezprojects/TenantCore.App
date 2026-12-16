using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TenantCore.Domain.Entities;
using TenantCore.Infrastructure.Persistence;
using TenantCore.Infrastructure.Repositories;
using TenantCore.Shared.Enums;

namespace TenantCore.Infrastructure.Tests.Repositories;

/// <summary>
/// ipd-clinical-flow: pins the EF behaviour the save handler relies on — mutating the TRACKED
/// aggregate (no Update() call) inserts the new child items, deletes the replaced ones, and every
/// row keeps its clinic's ApplicationId (D12). Also pins tenant filtering on every read.
/// </summary>
public class IpdClinicalRecordRepositoryTests : IDisposable
{
    private readonly string _dbName = Guid.NewGuid().ToString();
    private readonly Guid _appId = Guid.NewGuid();
    private readonly Guid _registrationId = Guid.NewGuid();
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

    private async Task<Guid> SeedRecordAsync(params (HistoryItemType, string)[] items)
    {
        var repository = new IpdClinicalRecordRepository(NewContext());
        var record = IpdClinicalRecord.Create(_appId, _registrationId, Guid.NewGuid(), Guid.NewGuid(), "Dr. Rao");
        record.ReplaceItems(items);
        await repository.AddAsync(record);
        await repository.SaveChangesAsync();
        return record.Id;
    }

    [Fact]
    public async Task ReplacingItemsOnTheTrackedRecord_InsertsNewAndDeletesOld_AllWithTheClinicsApplicationId()
    {
        await SeedRecordAsync((HistoryItemType.Diagnosis, "Old diagnosis"), (HistoryItemType.FamilyHistory, "Not Significant"));

        var writeRepository = new IpdClinicalRecordRepository(NewContext());
        var tracked = await writeRepository.GetByRegistrationAsync(_registrationId, _appId, tracking: true);
        tracked!.ReplaceItems([(HistoryItemType.Diagnosis, "Pre-eclampsia"), (HistoryItemType.TreatedWith, "IV fluids")]);
        await writeRepository.SaveChangesAsync();

        var readContext = NewContext();
        var items = await readContext.IpdClinicalRecordItems.AsNoTracking().ToListAsync();
        items.Select(i => i.Value).Should().BeEquivalentTo(["Pre-eclampsia", "IV fluids"]);
        items.Should().OnlyContain(i => i.ApplicationId == _appId && i.IpdClinicalRecordId == tracked.Id);
    }

    [Fact]
    public async Task AddingAnAddendumToTheTrackedRecord_PersistsItWithTheClinicsApplicationId()
    {
        await SeedRecordAsync((HistoryItemType.Diagnosis, "Pre-eclampsia"));

        var writeRepository = new IpdClinicalRecordRepository(NewContext());
        var tracked = await writeRepository.GetByRegistrationAsync(_registrationId, _appId, tracking: true);
        tracked!.Finalize(IpdStatus.Discharged, Guid.NewGuid(), "Dr. Rao");
        tracked.AddAddendum("Hb 11.2 reported", Guid.NewGuid(), "Dr. Mehta");
        await writeRepository.SaveChangesAsync();

        var reloaded = await new IpdClinicalRecordRepository(NewContext()).GetByRegistrationAsync(_registrationId, _appId, tracking: false);
        reloaded!.Status.Should().Be(IpdClinicalRecordStatus.Finalized);
        reloaded.Addenda.Should().ContainSingle(a => a.Text == "Hb 11.2 reported" && a.ApplicationId == _appId);
    }

    [Fact]
    public async Task GetByRegistration_ForAnotherClinic_ReturnsNull()
    {
        await SeedRecordAsync((HistoryItemType.Diagnosis, "Pre-eclampsia"));

        var result = await new IpdClinicalRecordRepository(NewContext())
            .GetByRegistrationAsync(_registrationId, Guid.NewGuid(), tracking: false);

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetStatuses_ReturnsOnlyThisClinicsRecords()
    {
        await SeedRecordAsync((HistoryItemType.Diagnosis, "Pre-eclampsia"));
        var repository = new IpdClinicalRecordRepository(NewContext());

        var mine = await repository.GetStatusesForRegistrationsAsync([_registrationId, Guid.NewGuid()], _appId);
        var otherClinic = await repository.GetStatusesForRegistrationsAsync([_registrationId], Guid.NewGuid());

        mine.Should().ContainSingle().Which.Should().Be(new KeyValuePair<Guid, IpdClinicalRecordStatus>(_registrationId, IpdClinicalRecordStatus.Draft));
        otherClinic.Should().BeEmpty();
    }
}
