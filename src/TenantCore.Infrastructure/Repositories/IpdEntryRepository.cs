using Microsoft.EntityFrameworkCore;
using TenantCore.Domain.Common;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Interfaces;
using TenantCore.Infrastructure.Persistence;

namespace TenantCore.Infrastructure.Repositories;

/// <summary>
/// ipd-clinical-flow D2: the generic repository behind every IIpdEntryRepository&lt;T&gt;, registered
/// as an open generic. Entry types with child rows subclass it and override <see cref="IncludeChildren"/>
/// (and get their own closed registration, which wins over the open generic).
/// </summary>
public class IpdEntryRepository<TEntry>(ClinicDbContext dbContext)
    : ClinicRepository<TEntry>(dbContext), IIpdEntryRepository<TEntry>
    where TEntry : IpdEntryBase
{
    /// <summary>Hook for entry types with child collections (e.g. progress-note list items).</summary>
    protected virtual IQueryable<TEntry> IncludeChildren(IQueryable<TEntry> query, Guid applicationId) => query;

    private IQueryable<TEntry> ForRegistration(Guid ipdRegistrationId, Guid applicationId) =>
        IncludeChildren(DbSet, applicationId)
            .Where(e => e.ApplicationId == applicationId &&
                        e.IpdRegistrationId == ipdRegistrationId &&
                        !e.IsDeleted);

    public async Task<IReadOnlyList<TEntry>> ListForRegistrationAsync(
        Guid ipdRegistrationId, Guid applicationId, DateTime? fromUtc = null, DateTime? toUtc = null, CancellationToken ct = default)
    {
        var query = ForRegistration(ipdRegistrationId, applicationId).AsNoTracking();
        if (fromUtc is not null) query = query.Where(e => e.RecordedAt >= fromUtc);
        if (toUtc is not null) query = query.Where(e => e.RecordedAt < toUtc);

        return await query
            .OrderBy(e => e.RecordedAt)
            .Take(IIpdEntryRepository<TEntry>.MaxRows)
            .ToListAsync(ct);
    }

    public async Task<TEntry?> GetForRegistrationAsync(Guid id, Guid ipdRegistrationId, Guid applicationId, CancellationToken ct = default)
        => await ForRegistration(ipdRegistrationId, applicationId).FirstOrDefaultAsync(e => e.Id == id, ct);
}

/// <summary>Procedure records carry list items — loaded with the record, filtered by clinic too (D12).</summary>
public sealed class IpdProcedureRecordRepository(ClinicDbContext dbContext) : IpdEntryRepository<IpdProcedureRecord>(dbContext)
{
    protected override IQueryable<IpdProcedureRecord> IncludeChildren(IQueryable<IpdProcedureRecord> query, Guid applicationId)
        => query.Include(p => p.Items.Where(i => i.ApplicationId == applicationId)).AsSplitQuery();
}

/// <summary>Lab values: the generic behaviour plus set-level reads (edits/deletes act on a whole set).</summary>
public sealed class IpdLabResultRepository(ClinicDbContext dbContext)
    : IpdEntryRepository<IpdLabResult>(dbContext), IIpdLabResultRepository
{
    public async Task<IReadOnlyList<IpdLabResult>> GetSetForRegistrationAsync(
        Guid resultSetId, Guid ipdRegistrationId, Guid applicationId, CancellationToken ct = default)
        => await DbSet
            .Where(l => l.ResultSetId == resultSetId && l.IpdRegistrationId == ipdRegistrationId &&
                        l.ApplicationId == applicationId && !l.IsDeleted)
            .ToListAsync(ct);
}

/// <summary>Progress notes carry list items — loaded with the note, filtered by clinic too (D12).</summary>
public sealed class IpdClinicalNoteRepository(ClinicDbContext dbContext) : IpdEntryRepository<IpdClinicalNote>(dbContext)
{
    protected override IQueryable<IpdClinicalNote> IncludeChildren(IQueryable<IpdClinicalNote> query, Guid applicationId)
        => query.Include(n => n.Items.Where(i => i.ApplicationId == applicationId)).AsSplitQuery();
}
