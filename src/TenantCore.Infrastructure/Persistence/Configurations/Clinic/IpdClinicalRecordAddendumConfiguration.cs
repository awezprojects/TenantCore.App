using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TenantCore.Domain.Entities;

namespace TenantCore.Infrastructure.Persistence.Configurations.Clinic;

internal sealed class IpdClinicalRecordAddendumConfiguration : IEntityTypeConfiguration<IpdClinicalRecordAddendum>
{
    public void Configure(EntityTypeBuilder<IpdClinicalRecordAddendum> builder)
    {
        builder.ToTable("IpdClinicalRecordAddenda", "clinic");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();

        builder.Property(a => a.ApplicationId).IsRequired();
        builder.Property(a => a.IpdClinicalRecordId).IsRequired();
        builder.Property(a => a.Text).IsRequired().HasMaxLength(2000);
        builder.Property(a => a.AddedAt).IsRequired();
        builder.Property(a => a.AddedByUserId).IsRequired();
        builder.Property(a => a.AddedByName).IsRequired().HasMaxLength(150);

        builder.HasIndex(a => new { a.ApplicationId, a.IpdClinicalRecordId });

        builder.Property(a => a.CreatedAt).IsRequired();
        builder.Property(a => a.RowVersion).IsRowVersion();
    }
}
