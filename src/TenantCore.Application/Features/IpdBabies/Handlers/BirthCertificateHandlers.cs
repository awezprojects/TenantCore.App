using MediatR;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdBabies.Commands;
using TenantCore.Application.Features.IpdBabies.Translators;
using TenantCore.Application.Features.IpdClinicalRecords.Translators;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Exceptions;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Shared.Enums;

namespace TenantCore.Application.Features.IpdBabies.Handlers;

/// <summary>
/// ipd-clinical-flow D7: issues the clinic birth-certificate number on the first print and returns
/// the same certificate on every later call. Deliberately NOT gated by the finalize lock — a
/// certificate must still be printable after the clinical record is finalized.
/// </summary>
public sealed class IssueBirthCertificateHandler(
    IIpdRegistrationRepository registrationRepository,
    IIpdClinicalRecordRepository clinicalRecordRepository,
    IIpdBabyRecordRepository babyRepository,
    IClinicDocumentNumberCounterRepository counterRepository,
    IDoctorProfileRepository doctorProfileRepository,
    IApplicationAccessValidator accessValidator)
    : IRequestHandler<IssueBirthCertificateCommand, BirthCertificateDto>
{
    public const string CancelledMessage = "This admission was cancelled — no birth certificate can be issued.";
    public const string StillBirthMessage = "A birth certificate cannot be issued for a still birth.";
    public const string MotherAgeMissingMessage =
        "The mother's age is not known — record it on the clinical record (or the patient's date of birth) before printing the certificate.";

    public async Task<BirthCertificateDto> Handle(IssueBirthCertificateCommand request, CancellationToken cancellationToken)
    {
        if (!accessValidator.CanAccess(request.ApplicationId))
            throw new UnauthorizedAccessException("Access denied.");

        var registration = await registrationRepository.GetForClinicAsync(request.IpdRegistrationId, request.ApplicationId, cancellationToken)
            ?? throw new NotFoundException(nameof(IpdRegistration), request.IpdRegistrationId);
        if (registration.Status == IpdStatus.Cancelled)
            throw new InvalidOperationException(CancelledMessage);

        var baby = await babyRepository.GetForRegistrationAsync(request.BabyId, registration.Id, request.ApplicationId, cancellationToken)
            ?? throw new NotFoundException(nameof(IpdBabyRecord), request.BabyId);

        var record = await clinicalRecordRepository.GetByRegistrationAsync(registration.Id, request.ApplicationId, tracking: false, cancellationToken);

        // Everything that can refuse the issue is checked BEFORE a number is taken, so a refusal
        // never burns a certificate number.
        if (baby.IsStillBirth)
            throw new InvalidOperationException(StillBirthMessage);
        var motherAge = record?.PatientAgeYears
            ?? IpdClinicalRecordTranslator.ComputeAgeYears(registration.Patient?.DateOfBirth, DateOnly.FromDateTime(DateTime.Now))
            ?? throw new InvalidOperationException(MotherAgeMissingMessage);

        if (!baby.HasCertificate)
        {
            // Local year of issue — same local-date convention as the IPD admission number (OBS-1).
            var year = DateTime.Now.Year;
            var sequence = await counterRepository.NextAsync(request.ApplicationId, ClinicDocumentType.BirthCertificate, year, cancellationToken);
            baby.IssueCertificate(IpdBabyTranslator.CertificateNumber(year, sequence), request.UserId);
            await babyRepository.SaveChangesAsync(cancellationToken);
        }

        var babyCount = (await babyRepository.ListForRegistrationAsync(registration.Id, request.ApplicationId, cancellationToken)).Count;
        var doctorUserId = record?.DoctorUserId ?? registration.DoctorUserId;
        var doctorName = record?.DoctorName ?? registration.DoctorName;
        var doctorProfile = await doctorProfileRepository.GetByUserIdAsync(doctorUserId, cancellationToken);

        return IpdBabyTranslator.ToCertificateDto(baby, registration, motherAge, Math.Max(babyCount, 1), doctorName, doctorProfile);
    }
}

/// <summary>D7: Clinic Admin voids a certificate (typed reason kept on the row); the next print issues a new number.</summary>
public sealed class VoidBirthCertificateHandler(
    IIpdRegistrationRepository registrationRepository,
    IIpdBabyRecordRepository babyRepository,
    IApplicationAccessValidator accessValidator)
    : IRequestHandler<VoidBirthCertificateCommand>
{
    public async Task Handle(VoidBirthCertificateCommand request, CancellationToken cancellationToken)
    {
        if (!accessValidator.CanAccess(request.ApplicationId))
            throw new UnauthorizedAccessException("Access denied.");

        var registration = await registrationRepository.GetForClinicAsync(request.IpdRegistrationId, request.ApplicationId, cancellationToken)
            ?? throw new NotFoundException(nameof(IpdRegistration), request.IpdRegistrationId);
        var baby = await babyRepository.GetForRegistrationAsync(request.BabyId, registration.Id, request.ApplicationId, cancellationToken)
            ?? throw new NotFoundException(nameof(IpdBabyRecord), request.BabyId);

        baby.VoidCertificate(request.Reason, request.UserId);
        await babyRepository.SaveChangesAsync(cancellationToken);
    }
}
