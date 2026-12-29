using TenantCore.Domain.Common;
using TenantCore.Shared.Enums;

namespace TenantCore.Domain.Entities;

/// <summary>ipd-clinical-flow (spec §3): the doctor's progress note — vitals, findings and five master-list lists.</summary>
public class IpdClinicalNote : IpdEntryBase
{
    public const int MaxItemsPerList = 30;
    public const int MaxItems = 100;

    public static readonly IReadOnlySet<HistoryItemType> AllowedSections = new HashSet<HistoryItemType>
    {
        HistoryItemType.PerAbdomen,
        HistoryItemType.PerVaginum,
        HistoryItemType.BabyDetail,
        HistoryItemType.PresentingComplaint,   // "Complaints"
        HistoryItemType.Instruction
    };

    private readonly List<IpdClinicalNoteItem> _items = [];

    public string SeenByDoctorName { get; private set; } = string.Empty;
    public string? GeneralCondition { get; private set; }
    public decimal? TemperatureF { get; private set; }
    public int? PulsePerMin { get; private set; }
    public int? BpSystolic { get; private set; }
    public int? BpDiastolic { get; private set; }
    public int? Spo2Percent { get; private set; }
    public string? Cvs { get; private set; }
    public string? Rs { get; private set; }

    public IReadOnlyCollection<IpdClinicalNoteItem> Items => _items.AsReadOnly();

    private IpdClinicalNote() { }

    public static IpdClinicalNote Create(
        Guid applicationId, Guid ipdRegistrationId, DateTime recordedAtUtc, Guid userId, string userName,
        string seenByDoctorName, string? generalCondition, decimal? temperatureF, int? pulsePerMin,
        int? bpSystolic, int? bpDiastolic, int? spo2Percent, string? cvs, string? rs,
        IEnumerable<(HistoryItemType Section, string Value)> items)
    {
        var note = new IpdClinicalNote();
        note.InitializeEntry(applicationId, ipdRegistrationId, recordedAtUtc, userId, userName);
        note.Apply(seenByDoctorName, generalCondition, temperatureF, pulsePerMin, bpSystolic, bpDiastolic, spo2Percent, cvs, rs, items);
        return note;
    }

    public void Update(
        DateTime recordedAtUtc, Guid userId,
        string seenByDoctorName, string? generalCondition, decimal? temperatureF, int? pulsePerMin,
        int? bpSystolic, int? bpDiastolic, int? spo2Percent, string? cvs, string? rs,
        IEnumerable<(HistoryItemType Section, string Value)> items)
    {
        BeginEdit(recordedAtUtc, userId);
        Apply(seenByDoctorName, generalCondition, temperatureF, pulsePerMin, bpSystolic, bpDiastolic, spo2Percent, cvs, rs, items);
    }

    private void Apply(
        string seenByDoctorName, string? generalCondition, decimal? temperatureF, int? pulsePerMin,
        int? bpSystolic, int? bpDiastolic, int? spo2Percent, string? cvs, string? rs,
        IEnumerable<(HistoryItemType Section, string Value)> items)
    {
        SeenByDoctorName = seenByDoctorName.Trim();
        GeneralCondition = Clean(generalCondition);
        TemperatureF = temperatureF;
        PulsePerMin = pulsePerMin;
        BpSystolic = bpSystolic;
        BpDiastolic = bpDiastolic;
        Spo2Percent = spo2Percent;
        Cvs = Clean(cvs);
        Rs = Clean(rs);

        var cleaned = ClinicalListItems.Clean(items, AllowedSections, MaxItemsPerList, MaxItems, "progress note");
        _items.Clear();
        // D12: every child row carries the note's ApplicationId.
        _items.AddRange(cleaned.Select(i => IpdClinicalNoteItem.Create(ApplicationId, Id, i.Section, i.Value, i.SortOrder)));
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

/// <summary>One value in one list of an <see cref="IpdClinicalNote"/>. ApplicationId copied from the note (D12).</summary>
public class IpdClinicalNoteItem : BaseEntity
{
    public Guid ApplicationId { get; private set; }
    public Guid IpdClinicalNoteId { get; private set; }
    public HistoryItemType Section { get; private set; }
    public string Value { get; private set; } = string.Empty;
    public int SortOrder { get; private set; }

    private IpdClinicalNoteItem() { }

    internal static IpdClinicalNoteItem Create(Guid applicationId, Guid noteId, HistoryItemType section, string value, int sortOrder) => new()
    {
        Id = Guid.NewGuid(),
        ApplicationId = applicationId,
        IpdClinicalNoteId = noteId,
        Section = section,
        Value = value,
        SortOrder = sortOrder,
        CreatedAt = DateTime.UtcNow
    };
}
