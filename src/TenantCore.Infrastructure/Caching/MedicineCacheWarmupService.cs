using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TenantCore.Domain.Entities;
using TenantCore.Infrastructure.Persistence;

namespace TenantCore.Infrastructure.Caching;

/// <summary>
/// Keeps the system-medicine, medicine-type and dosage-form caches warm for the lifetime of the
/// process. Runs an initial fetch on startup and refreshes every <see cref="RefreshInterval"/>
/// after that — cache population never happens on a live request's clock. A failed refresh
/// leaves the previous snapshot in place and is retried after a short delay; the three caches are
/// only swapped in once every query in a cycle has succeeded, so they never disagree.
/// </summary>
public sealed class MedicineCacheWarmupService(
    IServiceScopeFactory scopeFactory,
    ILogger<MedicineCacheWarmupService> logger,
    TimeSpan? startupDelay = null,
    TimeSpan? failureRetryDelay = null) : BackgroundService
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(30);

    // DEF-IPDC-01: the full system catalogue (~250k rows) can take longer than 30 s to read on a
    // busy or small server. This runs in the background, off every request's clock, so it gets a
    // generous timeout. A timed-out warmup used to leave the cache cold for a whole interval.
    private static readonly TimeSpan QueryTimeout = TimeSpan.FromMinutes(3);

    /// <summary>
    /// How soon a failed refresh is retried. Requests are served by bounded SQL queries while the
    /// cache is cold, but they are slower than the snapshot, so it should not wait the full 30
    /// minutes. Overridable so a test does not have to sit through it.
    /// </summary>
    private readonly TimeSpan _failureRetryDelay = failureRetryDelay ?? TimeSpan.FromMinutes(1);

    /// <summary>
    /// How long the first fetch waits, so EF migrations and seeding can finish before it competes for
    /// locks on the Medicines table. Overridable purely so a test does not have to sit through the
    /// production settle window.
    /// </summary>
    private readonly TimeSpan _startupDelay = startupDelay ?? TimeSpan.FromSeconds(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Let EF migrations, seeding and other startup queries finish before competing for
        // shared locks on the Medicines table.
        try { await Task.Delay(_startupDelay, stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            var refreshed = await RefreshAsync(stoppingToken);

            try
            {
                await Task.Delay(refreshed ? RefreshInterval : _failureRetryDelay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    /// <returns>True when all three caches were swapped in; false when the refresh failed.</returns>
    private async Task<bool> RefreshAsync(CancellationToken ct)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();

            List<Medicine> systemMedicines;
            List<MedicineType> medicineTypes;
            List<MedicineDosageForm> dosageForms;

            if (dbContext.Database.IsRelational())
            {
                dbContext.Database.SetCommandTimeout(QueryTimeout);

                // Cache warmup is a best-effort snapshot — it never participates in any business
                // transaction and refreshes every 30 minutes, so dirty reads are fine. READ
                // UNCOMMITTED means the queries acquire no shared locks and can never be blocked
                // by a concurrent writer holding a lock on the Medicines table. Using EF Core's
                // transaction API (rather than a raw SET TRANSACTION ISOLATION LEVEL statement)
                // keeps this off the repo's no-raw-SQL rule while preserving the exact same
                // dirty-read behavior for the duration of the three loads below.
                await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.ReadUncommitted, ct);

                systemMedicines = await MedicineCacheQueries.LoadSystemMedicinesAsync(dbContext, ct);
                medicineTypes = await MedicineCacheQueries.LoadMedicineTypesAsync(dbContext, ct);
                dosageForms = await MedicineCacheQueries.LoadMedicineDosageFormsAsync(dbContext, ct);

                await transaction.CommitAsync(ct);
            }
            else
            {
                systemMedicines = await MedicineCacheQueries.LoadSystemMedicinesAsync(dbContext, ct);
                medicineTypes = await MedicineCacheQueries.LoadMedicineTypesAsync(dbContext, ct);
                dosageForms = await MedicineCacheQueries.LoadMedicineDosageFormsAsync(dbContext, ct);
            }

            scope.ServiceProvider.GetRequiredService<RefreshableCache<Medicine>>().Set(systemMedicines);
            scope.ServiceProvider.GetRequiredService<RefreshableCache<MedicineType>>().Set(medicineTypes);
            scope.ServiceProvider.GetRequiredService<RefreshableCache<MedicineDosageForm>>().Set(dosageForms);

            logger.LogInformation(
                "Medicine cache refreshed: {SystemMedicines} system medicines, {Types} medicine types, {Forms} dosage forms",
                systemMedicines.Count, medicineTypes.Count, dosageForms.Count);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Medicine cache refresh failed — continuing to serve the previous snapshot; retrying in {RetryDelay}",
                _failureRetryDelay);
            return false;
        }
    }
}
