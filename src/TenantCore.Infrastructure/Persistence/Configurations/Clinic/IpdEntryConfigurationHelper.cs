using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TenantCore.Domain.Common;
using TenantCore.Domain.Entities;

namespace TenantCore.Infrastructure.Persistence.Configurations.Clinic;

/// <summary>
/// ipd-clinical-flow D2/D12: the shared column set + tenant index of every IpdEntryBase table,
/// so all entry tables are configured identically (ApplicationId leads the main index).
/// </summary>
internal static class IpdEntryConfigurationHelper
{
    public const int NameMaxLength = 150;

    public static void ConfigureEntry<TEntry>(EntityTypeBuilder<TEntry> builder, string tableName)
        where TEntry : IpdEntryBase
    {
        builder.ToTable(tableName, "clinic");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.ApplicationId).IsRequired();
        builder.Property(e => e.IpdRegistrationId).IsRequired();
        builder.Property(e => e.RecordedAt).IsRequired();
        builder.Property(e => e.RecordedByUserId).IsRequired();
        builder.Property(e => e.RecordedByName).IsRequired().HasMaxLength(NameMaxLength);
        builder.Property(e => e.IsDeleted).IsRequired();

        builder.HasIndex(e => new { e.ApplicationId, e.IpdRegistrationId, e.RecordedAt });

        builder.HasOne<IpdRegistration>()
            .WithMany()
            .HasForeignKey(e => e.IpdRegistrationId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Property(e => e.CreatedAt).IsRequired();
        builder.Property(e => e.CreatedBy).HasMaxLength(256);
        builder.Property(e => e.UpdatedBy).HasMaxLength(256);
        builder.Property(e => e.RowVersion).IsRowVersion();
    }
}
