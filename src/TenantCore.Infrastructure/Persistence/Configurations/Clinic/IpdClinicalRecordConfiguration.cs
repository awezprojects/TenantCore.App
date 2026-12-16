using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TenantCore.Domain.Entities;

namespace TenantCore.Infrastructure.Persistence.Configurations.Clinic;

internal sealed class IpdClinicalRecordConfiguration : IEntityTypeConfiguration<IpdClinicalRecord>
{
    public void Configure(EntityTypeBuilder<IpdClinicalRecord> builder)
    {
        builder.ToTable("IpdClinicalRecords", "clinic");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();

        builder.Property(r => r.ApplicationId).IsRequired();
        builder.Property(r => r.IpdRegistrationId).IsRequired();
        builder.Property(r => r.PatientId).IsRequired();

        // 1:1 with the admission. D12: ApplicationId leads the tenant index.
        builder.HasIndex(r => r.IpdRegistrationId).IsUnique();
        builder.HasIndex(r => new { r.ApplicationId, r.IpdRegistrationId });
        builder.HasIndex(r => new { r.ApplicationId, r.PatientId });

        builder.HasOne<IpdRegistration>()
            .WithMany()
            .HasForeignKey(r => r.IpdRegistrationId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Property(r => r.DoctorUserId).IsRequired();
        builder.Property(r => r.DoctorName).IsRequired().HasMaxLength(150);
        builder.Property(r => r.RelativeName).HasMaxLength(150);
        builder.Property(r => r.RelativeRelation).HasMaxLength(50);
        builder.Property(r => r.MenstrualHistory).HasMaxLength(256);
        builder.Property(r => r.PostNatalPeriod).HasMaxLength(256);
        builder.Property(r => r.DischargeType).HasMaxLength(256);
        builder.Property(r => r.Status).IsRequired();
        builder.Property(r => r.FinalizedByName).HasMaxLength(150);

        builder.HasMany(r => r.Items)
            .WithOne()
            .HasForeignKey(i => i.IpdClinicalRecordId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(r => r.Items).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(r => r.Addenda)
            .WithOne()
            .HasForeignKey(a => a.IpdClinicalRecordId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(r => r.Addenda).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.CreatedBy).HasMaxLength(256);
        builder.Property(r => r.UpdatedBy).HasMaxLength(256);
        builder.Property(r => r.RowVersion).IsRowVersion();
    }
}
