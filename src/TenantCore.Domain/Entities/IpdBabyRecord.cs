using TenantCore.Domain.Common;
using TenantCore.Shared.Enums;

namespace TenantCore.Domain.Entities;

/// <summary>
/// ipd-clinical-flow (spec §5): one record per baby, belonging to the delivery admission and to
/// the mother. Holds the clinic birth-certificate number once issued (D7). Deletes are soft (D6).
/// </summary>
public class IpdBabyRecord : AuditableEntity
{
    public const int MaxBabiesPerAdmission = 9;

    public Guid ApplicationId { get; private set; }
    public Guid IpdRegistrationId { get; private set; }
    public Guid MotherPatientId { get; private set; }
    public int BabyOrder { get; private set; }
    public Gender Sex { get; private set; }
    public DateTime BirthDateTime { get; private set; }
    public int WeightGrams { get; private set; }
    public ModeOfBirth ModeOfBirth { get; private set; }
    public string? MctsNumber { get; private set; }
    public bool PrintOnCard { get; private set; }

    public string? CertificateNumber { get; private set; }
    public DateTime? CertificateIssuedAt { get; private set; }
    public Guid? CertificateIssuedByUserId { get; private set; }

    // Last void, kept on the row for traceability (the action log keeps the full history).
    public string? VoidedCertificateNumber { get; private set; }
    public string? CertificateVoidReason { get; private set; }
    public DateTime? CertificateVoidedAt { get; private set; }
    public Guid? CertificateVoidedByUserId { get; private set; }

    public bool IsDeleted { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public Guid? DeletedByUserId { get; private set; }

    public bool HasCertificate => CertificateNumber is not null;
    public bool IsStillBirth => ModeOfBirth == ModeOfBirth.StillBirth;

    private IpdBabyRecord() { }

    public static IpdBabyRecord Create(
        Guid applicationId,
        Guid ipdRegistrationId,
        Guid motherPatientId,
        int babyOrder,
        Gender sex,
        DateTime birthDateTimeUtc,
        int weightGrams,
        ModeOfBirth modeOfBirth,
        string? mctsNumber,
        bool printOnCard,
        Guid createdByUserId)
    {
        if (babyOrder is < 1 or > MaxBabiesPerAdmission)
            throw new InvalidOperationException($"An admission can have at most {MaxBabiesPerAdmission} baby records.");

        var baby = new IpdBabyRecord
        {
            Id = Guid.NewGuid(),
            ApplicationId = applicationId,
            IpdRegistrationId = ipdRegistrationId,
            MotherPatientId = motherPatientId,
            BabyOrder = babyOrder,
            CreatedAt = DateTime.UtcNow
        };
        baby.Apply(sex, birthDateTimeUtc, weightGrams, modeOfBirth, mctsNumber, printOnCard);
        baby.SetCreatedBy(createdByUserId.ToString());
        return baby;
    }

    /// <summary>
    /// D7: once a certificate is issued, the facts it states (sex, birth date-time, weight, and
    /// still-birth status) are locked — a Clinic Admin must void the certificate first. MCTS
    /// number and the print tick may still change.
    /// </summary>
    public void Update(
        Gender sex, DateTime birthDateTimeUtc, int weightGrams, ModeOfBirth modeOfBirth,
        string? mctsNumber, bool printOnCard, Guid updatedByUserId)
    {
        EnsureNotDeleted();

        if (HasCertificate &&
            (sex != Sex || birthDateTimeUtc != BirthDateTime || weightGrams != WeightGrams || modeOfBirth != ModeOfBirth))
        {
            throw new InvalidOperationException(
                $"Birth certificate {CertificateNumber} has been issued for this baby — a Clinic Admin must void it before sex, date, time, weight or mode of birth can change.");
        }

        Apply(sex, birthDateTimeUtc, weightGrams, modeOfBirth, mctsNumber, printOnCard);
        SetUpdatedBy(updatedByUserId.ToString());
    }

    public void IssueCertificate(string certificateNumber, Guid issuedByUserId)
    {
        EnsureNotDeleted();
        if (IsStillBirth)
            throw new InvalidOperationException("A birth certificate cannot be issued for a still birth.");
        if (HasCertificate)
            throw new InvalidOperationException("A birth certificate has already been issued for this baby.");

        CertificateNumber = certificateNumber;
        CertificateIssuedAt = DateTime.UtcNow;
        CertificateIssuedByUserId = issuedByUserId;
        SetUpdatedBy(issuedByUserId.ToString());
    }

    /// <summary>Clears the certificate so it can be re-issued (with a new number). Returns the voided number.</summary>
    public string VoidCertificate(string reason, Guid voidedByUserId)
    {
        EnsureNotDeleted();
        if (!HasCertificate)
            throw new InvalidOperationException("No birth certificate has been issued for this baby.");

        var voided = CertificateNumber!;
        VoidedCertificateNumber = voided;
        CertificateVoidReason = reason.Trim();
        CertificateVoidedAt = DateTime.UtcNow;
        CertificateVoidedByUserId = voidedByUserId;

        CertificateNumber = null;
        CertificateIssuedAt = null;
        CertificateIssuedByUserId = null;
        SetUpdatedBy(voidedByUserId.ToString());
        return voided;
    }

    public void MarkDeleted(Guid deletedByUserId)
    {
        if (IsDeleted) return;
        if (HasCertificate)
            throw new InvalidOperationException(
                $"Birth certificate {CertificateNumber} has been issued for this baby — void it before deleting the record.");

        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
        DeletedByUserId = deletedByUserId;
        SetUpdatedBy(deletedByUserId.ToString());
    }

    private void Apply(Gender sex, DateTime birthDateTimeUtc, int weightGrams, ModeOfBirth modeOfBirth, string? mctsNumber, bool printOnCard)
    {
        Sex = sex;
        BirthDateTime = birthDateTimeUtc;
        WeightGrams = weightGrams;
        ModeOfBirth = modeOfBirth;
        MctsNumber = string.IsNullOrWhiteSpace(mctsNumber) ? null : mctsNumber.Trim();
        PrintOnCard = printOnCard;
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
            throw new InvalidOperationException("This baby record was deleted.");
    }
}
