using Microsoft.EntityFrameworkCore;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Interfaces;
using TenantCore.Infrastructure.Persistence;
using TenantCore.Shared.Enums;

namespace TenantCore.Infrastructure.Repositories;

public class IpdBabyRecordRepository(ClinicDbContext dbContext)
    : ClinicRepository<IpdBabyRecord>(dbContext), IIpdBabyRecordRepository
{
    public const string CertificateConflictMessage =
        "A certificate was issued for this baby at the same moment by someone else — reload and print again.";

    public async Task<IReadOnlyList<IpdBabyRecord>> ListForRegistrationAsync(Guid ipdRegistrationId, Guid applicationId, CancellationToken ct = default)
        => await DbSet
            .AsNoTracking()
            .Where(b => b.ApplicationId == applicationId && b.IpdRegistrationId == ipdRegistrationId && !b.IsDeleted)
            .OrderBy(b => b.BabyOrder)
            .ToListAsync(ct);

    public async Task<IpdBabyRecord?> GetForRegistrationAsync(Guid id, Guid ipdRegistrationId, Guid applicationId, CancellationToken ct = default)
        => await DbSet.FirstOrDefaultAsync(
            b => b.Id == id && b.IpdRegistrationId == ipdRegistrationId && b.ApplicationId == applicationId && !b.IsDeleted, ct);

    public async Task<IReadOnlyList<(IpdBabyRecord Baby, IpdRegistration Admission)>> GetDeliveriesInRangeAsync(
        DateTime fromUtc, DateTime toUtc, Guid applicationId, CancellationToken ct = default)
    {
        // Both sides filtered by clinic (D12) — the join can never pair rows of two clinics.
        var rows = await DbSet
            .AsNoTracking()
            .Where(b => b.ApplicationId == applicationId && !b.IsDeleted && b.BirthDateTime >= fromUtc && b.BirthDateTime < toUtc)
            .Join(
                DbContext.IpdRegistrations.AsNoTracking().Include(r => r.Patient)
                    .Where(r => r.ApplicationId == applicationId && r.Status != IpdStatus.Cancelled),
                b => b.IpdRegistrationId,
                r => r.Id,
                (b, r) => new { Baby = b, Admission = r })
            .OrderBy(x => x.Baby.BirthDateTime)
            .ToListAsync(ct);

        return rows.Select(x => (x.Baby, x.Admission)).ToList();
    }

    // D7: two simultaneous issues for the same baby (or a counter race) surface as 409, not 500.
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new InvalidOperationException(CertificateConflictMessage, ex);
        }
    }
}

public class ClinicDocumentNumberCounterRepository(ClinicDbContext dbContext) : IClinicDocumentNumberCounterRepository
{
    public async Task<int> NextAsync(Guid applicationId, ClinicDocumentType documentType, int year, CancellationToken ct = default)
    {
        var counters = dbContext.Set<ClinicDocumentNumberCounter>();
        var counter = counters.Local.FirstOrDefault(c => c.ApplicationId == applicationId && c.DocumentType == documentType && c.Year == year)
            ?? await counters.FirstOrDefaultAsync(c => c.ApplicationId == applicationId && c.DocumentType == documentType && c.Year == year, ct);

        if (counter is null)
        {
            counter = ClinicDocumentNumberCounter.Create(applicationId, documentType, year);
            await counters.AddAsync(counter, ct);
        }

        // Staged only — committed by the caller's SaveChanges with the document it numbers.
        return counter.Next();
    }
}
