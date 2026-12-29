using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TenantCore.Domain.Entities;

namespace TenantCore.Infrastructure.Persistence.Configurations.Clinic;

internal sealed class IpdClinicalRecordItemConfiguration : IEntityTypeConfiguration<IpdClinicalRecordItem>
{
    public void Configure(EntityTypeBuilder<IpdClinicalRecordItem> builder)
    {
        builder.ToTable("IpdClinicalRecordItems", "clinic");
        builder.HasKey(i => i.Id);
        // Never store-generated: a new item discovered through the tracked parent's collection
        // must be treated as Added, not Modified.
        builder.Property(i => i.Id).ValueGeneratedNever();

        builder.Property(i => i.ApplicationId).IsRequired();
        builder.Property(i => i.IpdClinicalRecordId).IsRequired();
        builder.Property(i => i.Section).IsRequired();
        builder.Property(i => i.Value).IsRequired().HasMaxLength(256);
        builder.Property(i => i.SortOrder).IsRequired();

        // D12: ApplicationId leads the tenant index on child rows too.
        builder.HasIndex(i => new { i.ApplicationId, i.IpdClinicalRecordId });
        builder.HasIndex(i => new { i.IpdClinicalRecordId, i.Section, i.SortOrder });

        builder.Property(i => i.CreatedAt).IsRequired();
        builder.Property(i => i.RowVersion).IsRowVersion();
    }
}
