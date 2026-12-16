using TenantCore.Domain.Common;
using TenantCore.Shared.Enums;

namespace TenantCore.Domain.Entities;

/// <summary>
/// ipd-clinical-flow: the doctor's clinical record for one IPD admission (1:1 with
/// <see cref="IpdRegistration"/>) — history, LMP/EDD, examination and discharge fields. List
/// sections are <see cref="IpdClinicalRecordItem"/> rows keyed by <see cref="HistoryItemType"/>.
/// Draft until finalized; once finalized it is locked and corrections are recorded as
/// <see cref="IpdClinicalRecordAddendum"/> rows (D6).
/// </summary>
public class IpdClinicalRecord : AuditableEntity
{
    public const int MaxItemsPerSection = 30;
    public const int MaxItems = 200;
    public const int DaysFromLmpToEdd = 280;

    // The 14 list sections a clinical record accepts (spec §2 / §9.1).
    public static readonly IReadOnlySet<HistoryItemType> AllowedSections = new HashSet<HistoryItemType>
    {
        HistoryItemType.PresentingComplaint,
        HistoryItemType.PastMedicalHistory,
        HistoryItemType.FamilyHistory,
        HistoryItemType.ObstetricHistory,
        HistoryItemType.Investigation,
        HistoryItemType.ClinicalExamination,
        HistoryItemType.Instruction,
        HistoryItemType.Diagnosis,
        HistoryItemType.ModeOfDelivery,
        HistoryItemType.ProcedureDone,
        HistoryItemType.TreatedWith,
        HistoryItemType.Complication,
        HistoryItemType.ConditionAtDischarge,
        HistoryItemType.AdviceOnDischarge
    };

    private readonly List<IpdClinicalRecordItem> _items = [];
    private readonly List<IpdClinicalRecordAddendum> _addenda = [];

    public Guid ApplicationId { get; private set; }
    public Guid IpdRegistrationId { get; private set; }
    public Guid PatientId { get; private set; }
    public Guid DoctorUserId { get; private set; }
    public string DoctorName { get; private set; } = string.Empty;
    public int? PatientAgeYears { get; private set; }
    public string? RelativeName { get; private set; }
    public string? RelativeRelation { get; private set; }
    public DateOnly? Lmp { get; private set; }
    public DateOnly? EddByLmp { get; private set; }
    public DateOnly? EddByUsg { get; private set; }
    public string? MenstrualHistory { get; private set; }
    public string? PostNatalPeriod { get; private set; }
    public string? DischargeType { get; private set; }
    public DateTime? PlannedDischargeAt { get; private set; }
    public IpdClinicalRecordStatus Status { get; private set; }
    public DateTime? FinalizedAt { get; private set; }
    public Guid? FinalizedByUserId { get; private set; }
    public string? FinalizedByName { get; private set; }

    public IReadOnlyCollection<IpdClinicalRecordItem> Items => _items.AsReadOnly();
    public IReadOnlyCollection<IpdClinicalRecordAddendum> Addenda => _addenda.AsReadOnly();

    public bool IsFinalized => Status == IpdClinicalRecordStatus.Finalized;

    private IpdClinicalRecord() { }

    public static IpdClinicalRecord Create(
        Guid applicationId,
        Guid ipdRegistrationId,
        Guid patientId,
        Guid doctorUserId,
        string doctorName) => new()
    {
        Id = Guid.NewGuid(),
        ApplicationId = applicationId,
        IpdRegistrationId = ipdRegistrationId,
        PatientId = patientId,
        DoctorUserId = doctorUserId,
        DoctorName = doctorName,
        Status = IpdClinicalRecordStatus.Draft,
        CreatedAt = DateTime.UtcNow
    };

    public void UpdateDetails(
        Guid doctorUserId,
        string doctorName,
        int? patientAgeYears,
        string? relativeName,
        string? relativeRelation,
        DateOnly? lmp,
        DateOnly? eddByLmp,
        DateOnly? eddByUsg,
        string? menstrualHistory,
        string? postNatalPeriod,
        string? dischargeType,
        DateTime? plannedDischargeAt)
    {
        EnsureDraft();

        DoctorUserId = doctorUserId;
        DoctorName = doctorName;
        PatientAgeYears = patientAgeYears;
        RelativeName = Clean(relativeName);
        RelativeRelation = Clean(relativeRelation);
        Lmp = lmp;
        // Naegele's rule, same as PregnancyTenure: EDD by LMP defaults to LMP + 280 days.
        EddByLmp = eddByLmp ?? lmp?.AddDays(DaysFromLmpToEdd);
        EddByUsg = eddByUsg;
        MenstrualHistory = Clean(menstrualHistory);
        PostNatalPeriod = Clean(postNatalPeriod);
        DischargeType = Clean(dischargeType);
        PlannedDischargeAt = plannedDischargeAt;
        SetUpdatedAt();
    }

    /// <summary>
    /// Replaces every list item. Values are trimmed, blanks dropped and case-insensitive
    /// duplicates inside a section removed (first kept). Each item copies this record's
    /// ApplicationId (D12). Sort order is the position inside its section.
    /// </summary>
    public void ReplaceItems(IEnumerable<(HistoryItemType Section, string Value)> items)
    {
        EnsureDraft();

        var cleaned = ClinicalListItems.Clean(items, AllowedSections, MaxItemsPerSection, MaxItems, "clinical record");

        _items.Clear();
        _items.AddRange(cleaned.Select(i => IpdClinicalRecordItem.Create(ApplicationId, Id, i.Section, i.Value, i.SortOrder)));
        SetUpdatedAt();
    }

    /// <summary>
    /// Locks the record (D6). The admission must already be discharged and at least one
    /// diagnosis recorded. There is no un-finalize — corrections go in as addenda.
    /// </summary>
    public void Finalize(IpdStatus registrationStatus, Guid userId, string userName)
    {
        EnsureDraft();

        if (registrationStatus != IpdStatus.Discharged)
            throw new InvalidOperationException("Discharge the patient before finalizing the clinical record.");

        if (!_items.Any(i => i.Section == HistoryItemType.Diagnosis))
            throw new InvalidOperationException("Record at least one diagnosis before finalizing the clinical record.");

        Status = IpdClinicalRecordStatus.Finalized;
        FinalizedAt = DateTime.UtcNow;
        FinalizedByUserId = userId;
        FinalizedByName = userName;
        SetUpdatedAt();
    }

    public IpdClinicalRecordAddendum AddAddendum(string text, Guid userId, string userName)
    {
        if (!IsFinalized)
            throw new InvalidOperationException("Addenda can only be added to a finalized clinical record — edit the draft instead.");

        var addendum = IpdClinicalRecordAddendum.Create(ApplicationId, Id, text.Trim(), userId, userName);
        _addenda.Add(addendum);
        return addendum;
    }

    private void EnsureDraft()
    {
        if (IsFinalized)
            throw new InvalidOperationException("The clinical record is finalized. Add an addendum instead.");
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
