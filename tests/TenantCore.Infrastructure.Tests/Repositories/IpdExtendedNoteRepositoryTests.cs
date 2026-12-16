using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TenantCore.Domain.Entities;
using TenantCore.Infrastructure.Persistence;
using TenantCore.Infrastructure.Repositories;
using TenantCore.Shared.Enums;

namespace TenantCore.Infrastructure.Tests.Repositories;

public class IpdExtendedNoteRepositoryTests : IDisposable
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

    [Fact]
    public async Task LabSet_ReturnsOnlyLiveRowsOfThatSetAdmissionAndClinic()
    {
        var setId = Guid.NewGuid();
        var deleted = IpdLabResult.Create(_appId, _registrationId, T0, Guid.NewGuid(), "x", setId, LabTestCode.Tlc, null, "1", null);
        deleted.MarkDeleted(Guid.NewGuid());
        var seed = NewContext();
        seed.IpdLabResults.AddRange(
            IpdLabResult.Create(_appId, _registrationId, T0, Guid.NewGuid(), "x", setId, LabTestCode.Hb, null, "11", null),
            deleted,
            IpdLabResult.Create(_appId, _registrationId, T0, Guid.NewGuid(), "x", Guid.NewGuid(), LabTestCode.Hb, null, "12", null),
            IpdLabResult.Create(Guid.NewGuid(), _registrationId, T0, Guid.NewGuid(), "x", setId, LabTestCode.Hb, null, "13", null));
        await seed.SaveChangesAsync();
        var repository = new IpdLabResultRepository(NewContext());

        var rows = await repository.GetSetForRegistrationAsync(setId, _registrationId, _appId);

        rows.Should().ContainSingle().Which.Value.Should().Be("11");
        (await repository.GetSetForRegistrationAsync(setId, Guid.NewGuid(), _appId)).Should().BeEmpty();
    }

    [Fact]
    public async Task Procedure_UpdatingTheTrackedRecord_ReplacesItemsAllWithTheClinicsApplicationId()
    {
        var record = IpdProcedureRecord.Create(_appId, _registrationId, T0, Guid.NewGuid(), "Dr. Rao", null,
            [(HistoryItemType.ProcedureDone, "Normal delivery")]);
        var seed = NewContext();
        seed.IpdProcedureRecords.Add(record);
        await seed.SaveChangesAsync();

        var writeRepository = new IpdProcedureRecordRepository(NewContext());
        var tracked = await writeRepository.GetForRegistrationAsync(record.Id, _registrationId, _appId);
        tracked!.Update(T0, Guid.NewGuid(), "Episiotomy repaired",
            [(HistoryItemType.ProcedureDone, "Episiotomy and repair"), (HistoryItemType.Surgeon, "Dr. Rao")]);
        await writeRepository.SaveChangesAsync();

        var items = await NewContext().IpdProcedureRecordItems.AsNoTracking().ToListAsync();
        items.Select(i => i.Value).Should().BeEquivalentTo(["Episiotomy and repair", "Dr. Rao"]);
        items.Should().OnlyContain(i => i.ApplicationId == _appId);

        var listed = await new IpdProcedureRecordRepository(NewContext()).ListForRegistrationAsync(_registrationId, _appId);
        listed.Should().ContainSingle().Which.Items.Should().HaveCount(2);
    }
}
