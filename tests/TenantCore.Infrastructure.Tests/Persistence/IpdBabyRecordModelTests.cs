using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TenantCore.Domain.Entities;
using TenantCore.Infrastructure.Persistence;

namespace TenantCore.Infrastructure.Tests.Persistence;

// The in-memory provider does not enforce unique indexes, so the race backstop is checked on the
// model itself: if this index is dropped or loses its filter, two live babies could share a number.
public class IpdBabyRecordModelTests
{
    [Fact]
    public void BabyOrder_IsUniquePerAdmission_AmongLiveBabiesOnly()
    {
        using var context = new ClinicDbContext(
            new DbContextOptionsBuilder<ClinicDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        var entity = context.Model.FindEntityType(typeof(IpdBabyRecord))!;
        var index = entity.GetIndexes().SingleOrDefault(i =>
            i.Properties.Select(p => p.Name).SequenceEqual(new[]
            {
                nameof(IpdBabyRecord.ApplicationId),
                nameof(IpdBabyRecord.IpdRegistrationId),
                nameof(IpdBabyRecord.BabyOrder)
            }));

        index.Should().NotBeNull();
        index!.IsUnique.Should().BeTrue();
        index.GetFilter().Should().Be("[IsDeleted] = 0");
    }
}
