using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TenantCore.Domain.Entities;

namespace TenantCore.Infrastructure.Persistence.Configurations.Clinic;

internal sealed class IpdBabyRecordConfiguration : IEntityTypeConfiguration<IpdBabyRecord>
{
    public void Configure(EntityTypeBuilder<IpdBabyRecord> builder)
    {
        builder.ToTable("IpdBabyRecords", "clinic", t =>
        {
            t.HasCheckConstraint("CK_IpdBabyRecords_WeightGrams", "[WeightGrams] BETWEEN 300 AND 6500");
            t.HasCheckConstraint("CK_IpdBabyRecords_BabyOrder", "[BabyOrder] BETWEEN 1 AND 9");
        });
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).ValueGeneratedNever();

        builder.Property(b => b.ApplicationId).IsRequired();
        builder.Property(b => b.IpdRegistrationId).IsRequired();
        builder.Property(b => b.MotherPatientId).IsRequired();
        builder.Property(b => b.BabyOrder).IsRequired();
        builder.Property(b => b.Sex).IsRequired();
        builder.Property(b => b.BirthDateTime).IsRequired();
        builder.Property(b => b.WeightGrams).IsRequired();
        builder.Property(b => b.ModeOfBirth).IsRequired();
        builder.Property(b => b.MctsNumber).HasMaxLength(20);
        builder.Property(b => b.PrintOnCard).IsRequired();
        builder.Property(b => b.CertificateNumber).HasMaxLength(30);
        builder.Property(b => b.VoidedCertificateNumber).HasMaxLength(30);
        builder.Property(b => b.CertificateVoidReason).HasMaxLength(250);
        builder.Property(b => b.IsDeleted).IsRequired();

        // D12: ApplicationId leads every tenant index.
        builder.HasIndex(b => new { b.ApplicationId, b.IpdRegistrationId });
        builder.HasIndex(b => new { b.ApplicationId, b.BirthDateTime });   // deliveries register
        builder.HasIndex(b => new { b.ApplicationId, b.MotherPatientId });
        // D7: a certificate number is unique within a clinic — the backstop against a counter race.
        builder.HasIndex(b => new { b.ApplicationId, b.CertificateNumber })
            .IsUnique()
            .HasFilter("[CertificateNumber] IS NOT NULL");
        // A live baby's number is unique within its admission — the backstop for two simultaneous
        // "add baby" saves that both read the same list and pick the same lowest free number. The
        // loser's DbUpdateException (2601) becomes a 409 in ExceptionHandlingMiddleware. Deleted
        // rows are excluded so a deleted baby's number can be reused.
        builder.HasIndex(b => new { b.ApplicationId, b.IpdRegistrationId, b.BabyOrder })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        builder.HasOne<IpdRegistration>()
            .WithMany()
            .HasForeignKey(b => b.IpdRegistrationId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Property(b => b.CreatedAt).IsRequired();
        builder.Property(b => b.CreatedBy).HasMaxLength(256);
        builder.Property(b => b.UpdatedBy).HasMaxLength(256);
        builder.Property(b => b.RowVersion).IsRowVersion();
    }
}

internal sealed class ClinicDocumentNumberCounterConfiguration : IEntityTypeConfiguration<ClinicDocumentNumberCounter>
{
    public void Configure(EntityTypeBuilder<ClinicDocumentNumberCounter> builder)
    {
        builder.ToTable("ClinicDocumentNumberCounters", "clinic");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.ApplicationId).IsRequired();
        builder.Property(c => c.DocumentType).IsRequired();
        builder.Property(c => c.Year).IsRequired();
        builder.Property(c => c.LastSequence).IsRequired();

        builder.HasIndex(c => new { c.ApplicationId, c.DocumentType, c.Year }).IsUnique();

        builder.Property(c => c.CreatedAt).IsRequired();
        // Concurrency token: two simultaneous issues cannot both advance from the same value.
        builder.Property(c => c.RowVersion).IsRowVersion();
    }
}
