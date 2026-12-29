using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TenantCore.Domain.Entities;

namespace TenantCore.Infrastructure.Persistence.Configurations.Clinic;

internal sealed class IpdPvExaminationConfiguration : IEntityTypeConfiguration<IpdPvExamination>
{
    public void Configure(EntityTypeBuilder<IpdPvExamination> builder)
    {
        IpdEntryConfigurationHelper.ConfigureEntry(builder, "IpdPvExaminations");
        builder.Property(p => p.DoneByName).IsRequired().HasMaxLength(IpdEntryConfigurationHelper.NameMaxLength);
        builder.Property(p => p.CervicalOs).HasMaxLength(50);
        builder.Property(p => p.Effacement).HasMaxLength(50);
        builder.Property(p => p.Station).HasMaxLength(50);
        builder.Property(p => p.Presentation).HasMaxLength(50);
        builder.Property(p => p.Membranes).HasMaxLength(100);
        builder.Property(p => p.Pelvis).HasMaxLength(100);
        builder.Property(p => p.Caput).HasMaxLength(50);
        builder.Property(p => p.Moulding).HasMaxLength(50);
        builder.Property(p => p.Others).HasMaxLength(1000);
    }
}

internal sealed class IpdMedicationChartEntryConfiguration : IEntityTypeConfiguration<IpdMedicationChartEntry>
{
    public void Configure(EntityTypeBuilder<IpdMedicationChartEntry> builder)
    {
        IpdEntryConfigurationHelper.ConfigureEntry(builder, "IpdMedicationChartEntries");
        // No FK to Medicines: system medicines have no clinic, and the snapshot name is what prints.
        builder.Property(m => m.MedicineId);
        builder.Property(m => m.DrugName).IsRequired().HasMaxLength(256);
        builder.Property(m => m.Dose).HasMaxLength(100);
        builder.Property(m => m.Route).HasMaxLength(50);
        builder.Property(m => m.SisterName).IsRequired().HasMaxLength(IpdEntryConfigurationHelper.NameMaxLength);
    }
}

internal sealed class IpdLabResultConfiguration : IEntityTypeConfiguration<IpdLabResult>
{
    public void Configure(EntityTypeBuilder<IpdLabResult> builder)
    {
        IpdEntryConfigurationHelper.ConfigureEntry(builder, "IpdLabResults");
        builder.Property(l => l.ResultSetId).IsRequired();
        builder.Property(l => l.TestCode).IsRequired();
        builder.Property(l => l.TestName).HasMaxLength(100);
        builder.Property(l => l.Value).IsRequired().HasMaxLength(100);
        builder.Property(l => l.Unit).HasMaxLength(20);
        builder.HasIndex(l => new { l.ApplicationId, l.IpdRegistrationId, l.ResultSetId });
    }
}

internal sealed class IpdProcedureRecordConfiguration : IEntityTypeConfiguration<IpdProcedureRecord>
{
    public void Configure(EntityTypeBuilder<IpdProcedureRecord> builder)
    {
        IpdEntryConfigurationHelper.ConfigureEntry(builder, "IpdProcedureRecords");
        builder.Property(p => p.Notes).HasMaxLength(4000);

        builder.HasMany(p => p.Items)
            .WithOne()
            .HasForeignKey(i => i.IpdProcedureRecordId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class IpdProcedureRecordItemConfiguration : IEntityTypeConfiguration<IpdProcedureRecordItem>
{
    public void Configure(EntityTypeBuilder<IpdProcedureRecordItem> builder)
    {
        builder.ToTable("IpdProcedureRecordItems", "clinic");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();

        builder.Property(i => i.ApplicationId).IsRequired();
        builder.Property(i => i.IpdProcedureRecordId).IsRequired();
        builder.Property(i => i.Section).IsRequired();
        builder.Property(i => i.Value).IsRequired().HasMaxLength(256);
        builder.Property(i => i.SortOrder).IsRequired();

        // D12: ApplicationId leads the tenant index on child rows too.
        builder.HasIndex(i => new { i.ApplicationId, i.IpdProcedureRecordId });

        builder.Property(i => i.CreatedAt).IsRequired();
        builder.Property(i => i.RowVersion).IsRowVersion();
    }
}
