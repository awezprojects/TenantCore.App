using TenantCore.Domain.Entities;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Application.Features.IpdBabies.Translators;

public static class IpdBabyTranslator
{
    public const string CertificatePrefix = "BC";

    public static IpdBabyRecordDto ToDto(IpdBabyRecord e) => new(
        e.Id, e.IpdRegistrationId, e.MotherPatientId, e.BabyOrder, e.Sex, e.BirthDateTime, e.WeightGrams,
        e.ModeOfBirth, e.MctsNumber, e.PrintOnCard, e.CertificateNumber, e.CertificateIssuedAt, e.CreatedAt);

    /// <summary>D7 format: BC-{year}-{sequence:D4}, year = local year of issue.</summary>
    public static string CertificateNumber(int year, int sequence) => $"{CertificatePrefix}-{year}-{sequence:D4}";

    public static BirthCertificateDto ToCertificateDto(
        IpdBabyRecord baby, IpdRegistration admission, int motherAgeYears, int babyCount,
        string doctorName, DoctorProfile? doctorProfile)
    {
        var mother = admission.Patient;
        return new BirthCertificateDto(
            BabyId: baby.Id,
            IpdRegistrationId: admission.Id,
            CertificateNumber: baby.CertificateNumber!,
            IssuedAt: baby.CertificateIssuedAt!.Value,
            MotherName: mother is null ? string.Empty : $"{mother.FirstName} {mother.LastName}".Trim(),
            MotherAgeYears: motherAgeYears,
            Sex: baby.Sex,
            BirthDateTime: baby.BirthDateTime,
            WeightGrams: baby.WeightGrams,
            ModeOfBirth: baby.ModeOfBirth,
            MctsNumber: baby.MctsNumber,
            BabyOrder: baby.BabyOrder,
            BabyCount: babyCount,
            DoctorName: doctorName,
            DoctorQualification: doctorProfile?.QualificationDetails,
            DoctorSpeciality: doctorProfile?.Speciality?.Name ?? doctorProfile?.Specialty,
            DoctorRegistrationNumber: string.IsNullOrWhiteSpace(doctorProfile?.RegistrationNumber) ? null : doctorProfile.RegistrationNumber);
    }

    /// <summary>Card Child-details block: ticked babies only, numbered 1..n in birth order.</summary>
    public static IReadOnlyList<IpdDischargeCardBabyDto> ToCardBabies(IEnumerable<IpdBabyRecord> babies) =>
        babies
            .Where(b => b.PrintOnCard && !b.IsDeleted)
            .OrderBy(b => b.BirthDateTime).ThenBy(b => b.BabyOrder)
            .Select((b, i) => new IpdDischargeCardBabyDto(i + 1, b.Sex, b.WeightGrams, b.BirthDateTime, b.ModeOfBirth))
            .ToList();
}
