using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TenantCore.Domain.Entities;

namespace TenantCore.Infrastructure.Persistence.Configurations.Clinic;

internal sealed class IpdDocumentConfiguration : IEntityTypeConfiguration<IpdDocument>
{
    public void Configure(EntityTypeBuilder<IpdDocument> builder)
    {
        IpdEntryConfigurationHelper.ConfigureEntry(builder, "IpdDocuments");
        builder.Property(d => d.DisplayName).IsRequired().HasMaxLength(150);
        builder.Property(d => d.OriginalFileName).IsRequired().HasMaxLength(255);
        builder.Property(d => d.ContentType).IsRequired().HasMaxLength(100);
        builder.Property(d => d.SizeBytes).IsRequired();
        builder.Property(d => d.BlobPath).IsRequired().HasMaxLength(500);
    }
}
