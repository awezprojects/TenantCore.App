using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TenantCore.Domain.Entities;

namespace TenantCore.Infrastructure.Persistence.Configurations.Clinic;

internal sealed class IpdClinicalNoteConfiguration : IEntityTypeConfiguration<IpdClinicalNote>
{
    public void Configure(EntityTypeBuilder<IpdClinicalNote> builder)
    {
        IpdEntryConfigurationHelper.ConfigureEntry(builder, "IpdClinicalNotes");

        builder.Property(n => n.SeenByDoctorName).IsRequired().HasMaxLength(IpdEntryConfigurationHelper.NameMaxLength);
        builder.Property(n => n.GeneralCondition).HasMaxLength(256);
        builder.Property(n => n.TemperatureF).HasPrecision(4, 1);
        builder.Property(n => n.Cvs).HasMaxLength(256);
        builder.Property(n => n.Rs).HasMaxLength(256);

        builder.HasMany(n => n.Items)
            .WithOne()
            .HasForeignKey(i => i.IpdClinicalNoteId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(n => n.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class IpdClinicalNoteItemConfiguration : IEntityTypeConfiguration<IpdClinicalNoteItem>
{
    public void Configure(EntityTypeBuilder<IpdClinicalNoteItem> builder)
    {
        builder.ToTable("IpdClinicalNoteItems", "clinic");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();

        builder.Property(i => i.ApplicationId).IsRequired();
        builder.Property(i => i.IpdClinicalNoteId).IsRequired();
        builder.Property(i => i.Section).IsRequired();
        builder.Property(i => i.Value).IsRequired().HasMaxLength(256);
        builder.Property(i => i.SortOrder).IsRequired();

        // D12: ApplicationId leads the tenant index on child rows too.
        builder.HasIndex(i => new { i.ApplicationId, i.IpdClinicalNoteId });

        builder.Property(i => i.CreatedAt).IsRequired();
        builder.Property(i => i.RowVersion).IsRowVersion();
    }
}

internal sealed class IpdNursingNoteConfiguration : IEntityTypeConfiguration<IpdNursingNote>
{
    public void Configure(EntityTypeBuilder<IpdNursingNote> builder)
    {
        IpdEntryConfigurationHelper.ConfigureEntry(builder, "IpdNursingNotes");
        builder.Property(n => n.SisterName).IsRequired().HasMaxLength(IpdEntryConfigurationHelper.NameMaxLength);
        builder.Property(n => n.Note).IsRequired().HasMaxLength(2000);
    }
}

internal sealed class IpdTemperatureEntryConfiguration : IEntityTypeConfiguration<IpdTemperatureEntry>
{
    public void Configure(EntityTypeBuilder<IpdTemperatureEntry> builder)
    {
        IpdEntryConfigurationHelper.ConfigureEntry(builder, "IpdTemperatureEntries");
        builder.Property(t => t.SisterName).IsRequired().HasMaxLength(IpdEntryConfigurationHelper.NameMaxLength);
        builder.Property(t => t.TemperatureF).IsRequired().HasPrecision(4, 1);
    }
}

internal sealed class IpdMonitoringEntryConfiguration : IEntityTypeConfiguration<IpdMonitoringEntry>
{
    public void Configure(EntityTypeBuilder<IpdMonitoringEntry> builder)
    {
        IpdEntryConfigurationHelper.ConfigureEntry(builder, "IpdMonitoringEntries");
        builder.Property(m => m.SisterName).IsRequired().HasMaxLength(IpdEntryConfigurationHelper.NameMaxLength);
        builder.Property(m => m.Bleeding).HasMaxLength(100);
        builder.Property(m => m.Other).HasMaxLength(500);
    }
}
