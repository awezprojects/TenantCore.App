using TenantCore.Domain.Entities;
using TenantCore.Domain.Exceptions;

namespace TenantCore.Application.Features.IpdNotes.Services;

/// <summary>
/// ipd-clinical-flow: the "when may an entry be dated" rule, shared by every repeatable IPD entry.
/// RecordedAt is the clinical time of the observation (entered by the user), which may well be
/// earlier than when it is typed in (late charting is normal) — but it must fall inside the stay.
/// </summary>
public static class IpdEntryRules
{
    /// <summary>An observation can be charted up to one day before the admission was registered (e.g. labour on arrival).</summary>
    public static readonly TimeSpan BeforeAdmissionAllowance = TimeSpan.FromDays(1);

    /// <summary>Discharge-time readings are often taken just after the discharge is keyed in.</summary>
    public static readonly TimeSpan AfterDischargeAllowance = TimeSpan.FromHours(1);

    /// <summary>Tolerance for client/server clock skew.</summary>
    public static readonly TimeSpan ClockSkew = TimeSpan.FromMinutes(5);

    /// <summary>A baby may be born shortly before the admission is keyed in (spec §5 "real date-time").</summary>
    public static readonly TimeSpan BirthBeforeAdmissionAllowance = TimeSpan.FromHours(48);

    /// <summary>
    /// Normalises <paramref name="recordedAt"/> to UTC and checks it lies within the stay.
    /// Throws <see cref="DomainValidationException"/> (400) otherwise.
    /// </summary>
    public static DateTime ValidRecordedAt(
        DateTime recordedAt, IpdRegistration registration, DateTime? utcNow = null, TimeSpan? beforeAdmissionAllowance = null)
    {
        var now = utcNow ?? DateTime.UtcNow;
        var utc = recordedAt.Kind switch
        {
            DateTimeKind.Local => recordedAt.ToUniversalTime(),
            DateTimeKind.Unspecified => DateTime.SpecifyKind(recordedAt, DateTimeKind.Utc),
            _ => recordedAt
        };

        if (utc > now + ClockSkew)
            throw new DomainValidationException("The entry time cannot be in the future.");

        if (utc < registration.AdmissionDate - (beforeAdmissionAllowance ?? BeforeAdmissionAllowance))
            throw new DomainValidationException("The entry time is before this admission.");

        if (registration.DischargeDate is { } discharged && utc > discharged + AfterDischargeAllowance)
            throw new DomainValidationException("The entry time is after the patient was discharged.");

        return utc;
    }
}
