using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using TenantCore.Domain.Entities;
using TenantCore.Infrastructure.Caching;
using TenantCore.Infrastructure.Persistence;

namespace TenantCore.Infrastructure.Tests.Caching;

public class MedicineCacheWarmupServiceTests
{
    [Fact]
    public async Task StartAsync_PopulatesAllThreeCaches_FromDatabase()
    {
        var dbName = Guid.NewGuid().ToString();

        var services = new ServiceCollection();
        services.AddDbContext<ClinicDbContext>(o => o.UseInMemoryDatabase(dbName));
        services.AddSingleton<RefreshableCache<Medicine>>();
        services.AddSingleton<RefreshableCache<MedicineType>>();
        services.AddSingleton<RefreshableCache<MedicineDosageForm>>();
        var provider = services.BuildServiceProvider();

        using (var seedScope = provider.CreateScope())
        {
            var dbContext = seedScope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            dbContext.Set<Medicine>().Add(Medicine.Create(
                "Paracetamol", null, null, null, null, null, null, null, null,
                isGeneric: false, null, null, null, null, null, medicineTypeId: null, applicationId: null));
            dbContext.Set<MedicineType>().Add(MedicineType.Create("Antibiotic", null));
            dbContext.Set<MedicineDosageForm>().Add(MedicineDosageForm.Create("Tablet", null));
            await dbContext.SaveChangesAsync();
        }

        var service = new MedicineCacheWarmupService(
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<MedicineCacheWarmupService>.Instance,
            // The production settle window is 10s (migrations/seeding first); the test skips it so the
            // assertion below does not have to wait it out.
            startupDelay: TimeSpan.Zero);

        var medicineCache = provider.GetRequiredService<RefreshableCache<Medicine>>();
        var typeCache = provider.GetRequiredService<RefreshableCache<MedicineType>>();
        var formCache = provider.GetRequiredService<RefreshableCache<MedicineDosageForm>>();

        await service.StartAsync(CancellationToken.None);
        try
        {
            await WaitUntilAsync(() => medicineCache.Current is not null, TimeSpan.FromSeconds(5));

            medicineCache.Current.Should().ContainSingle(m => m.Name == "Paracetamol");
            typeCache.Current.Should().ContainSingle(t => t.Name == "Antibiotic");
            formCache.Current.Should().ContainSingle(f => f.Name == "Tablet");
        }
        finally
        {
            await service.StopAsync(CancellationToken.None);
        }
    }

    // DEF-IPDC-01: a failed (e.g. timed-out) warmup used to leave the cache cold for the full
    // 30-minute interval. It must be retried after the short failure delay instead.
    [Fact]
    public async Task FailedRefresh_IsRetriedAfterTheShortDelay_NotTheFullInterval()
    {
        var dbName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddDbContext<ClinicDbContext>(o => o.UseInMemoryDatabase(dbName));
        services.AddSingleton<RefreshableCache<Medicine>>();
        services.AddSingleton<RefreshableCache<MedicineType>>();
        services.AddSingleton<RefreshableCache<MedicineDosageForm>>();
        var provider = services.BuildServiceProvider();

        using (var seedScope = provider.CreateScope())
        {
            var dbContext = seedScope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            dbContext.Set<Medicine>().Add(Medicine.Create(
                "Paracetamol", null, null, null, null, null, null, null, null,
                isGeneric: false, null, null, null, null, null, medicineTypeId: null, applicationId: null));
            await dbContext.SaveChangesAsync();
        }

        var scopeFactory = new FailFirstScopeFactory(provider.GetRequiredService<IServiceScopeFactory>());
        var service = new MedicineCacheWarmupService(
            scopeFactory,
            NullLogger<MedicineCacheWarmupService>.Instance,
            startupDelay: TimeSpan.Zero,
            failureRetryDelay: TimeSpan.FromMilliseconds(50));

        var medicineCache = provider.GetRequiredService<RefreshableCache<Medicine>>();

        await service.StartAsync(CancellationToken.None);
        try
        {
            await WaitUntilAsync(() => medicineCache.Current is not null, TimeSpan.FromSeconds(5));

            scopeFactory.Calls.Should().BeGreaterThanOrEqualTo(2, "the first refresh failed and was retried");
            medicineCache.Current.Should().ContainSingle(m => m.Name == "Paracetamol");
        }
        finally
        {
            await service.StopAsync(CancellationToken.None);
        }
    }

    private sealed class FailFirstScopeFactory(IServiceScopeFactory inner) : IServiceScopeFactory
    {
        public int Calls { get; private set; }

        public IServiceScope CreateScope()
        {
            Calls++;
            if (Calls == 1)
                throw new InvalidOperationException("Simulated warmup failure (e.g. a SQL timeout).");
            return inner.CreateScope();
        }
    }

    private static async Task WaitUntilAsync(Func<bool> condition, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException("Condition was not met within the timeout.");

            await Task.Delay(20);
        }
    }
}
