using Microsoft.EntityFrameworkCore;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Interfaces;
using TenantCore.Infrastructure.Persistence;
using TenantCore.Shared.Enums;

namespace TenantCore.Infrastructure.Repositories;

public class IpdClinicalRecordRepository(ClinicDbContext dbContext)
    : ClinicRepository<IpdClinicalRecord>(dbContext), IIpdClinicalRecordRepository
{
    public const string ConcurrencyConflictMessage =
        "This clinical record was changed by someone else — reload it and try again.";

    public async Task<IpdClinicalRecord?> GetByRegistrationAsync(
        Guid ipdRegistrationId, Guid applicationId, bool tracking, CancellationToken ct = default)
    {
        // D12: child rows are filtered by ApplicationId as well, not only reached via the parent.
        var query = DbSet
            .Include(r => r.Items.Where(i => i.ApplicationId == applicationId))
            .Include(r => r.Addenda.Where(a => a.ApplicationId == applicationId))
            .AsSplitQuery()
            .Where(r => r.IpdRegistrationId == ipdRegistrationId && r.ApplicationId == applicationId);

        if (!tracking)
            query = query.AsNoTracking();

        return await query.FirstOrDefaultAsync(ct);
    }

    public async Task<Dictionary<Guid, IpdClinicalRecordStatus>> GetStatusesForRegistrationsAsync(
        IEnumerable<Guid> ipdRegistrationIds, Guid applicationId, CancellationToken ct = default)
    {
        var ids = ipdRegistrationIds.Distinct().ToList();
        if (ids.Count == 0) return [];

        return await DbSet
            .AsNoTracking()
            .Where(r => r.ApplicationId == applicationId && ids.Contains(r.IpdRegistrationId))
            .Select(r => new { r.IpdRegistrationId, r.Status })
            .ToDictionaryAsync(r => r.IpdRegistrationId, r => r.Status, ct);
    }

    public async Task<Dictionary<Guid, int>> GetPatientAgesForRegistrationsAsync(
        IEnumerable<Guid> ipdRegistrationIds, Guid applicationId, CancellationToken ct = default)
    {
        var ids = ipdRegistrationIds.Distinct().ToList();
        if (ids.Count == 0) return [];

        return await DbSet
            .AsNoTracking()
            .Where(r => r.ApplicationId == applicationId && ids.Contains(r.IpdRegistrationId) && r.PatientAgeYears != null)
            .Select(r => new { r.IpdRegistrationId, Age = r.PatientAgeYears!.Value })
            .ToDictionaryAsync(r => r.IpdRegistrationId, r => r.Age, ct);
    }

    public void SetExpectedRowVersion(IpdClinicalRecord record, byte[] rowVersion)
        => DbContext.Entry(record).Property(r => r.RowVersion).OriginalValue = rowVersion;

    // D10: a stale RowVersion surfaces as a 409 (InvalidOperationException → Conflict in
    // ExceptionHandlingMiddleware) instead of an unhandled 500.
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new InvalidOperationException(ConcurrencyConflictMessage, ex);
        }
    }
}
