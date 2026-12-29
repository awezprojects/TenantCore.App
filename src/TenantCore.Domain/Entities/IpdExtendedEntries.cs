using TenantCore.Domain.Common;
using TenantCore.Shared.Enums;

namespace TenantCore.Domain.Entities;

/// <summary>ipd-clinical-flow (spec §3): PV (vaginal) examination note.</summary>
public class IpdPvExamination : IpdEntryBase
{
    public string DoneByName { get; private set; } = string.Empty;
    public string? CervicalOs { get; private set; }
    public string? Effacement { get; private set; }
    public string? Station { get; private set; }
    public string? Presentation { get; private set; }
    public string? Membranes { get; private set; }
    public string? Pelvis { get; private set; }
    public string? Caput { get; private set; }
    public string? Moulding { get; private set; }
    public string? Others { get; private set; }

    private IpdPvExamination() { }

    public static IpdPvExamination Create(
        Guid applicationId, Guid ipdRegistrationId, DateTime recordedAtUtc, Guid userId, string userName,
        string doneByName, string? cervicalOs, string? effacement, string? station, string? presentation,
        string? membranes, string? pelvis, string? caput, string? moulding, string? others)
    {
        var entry = new IpdPvExamination();
        entry.InitializeEntry(applicationId, ipdRegistrationId, recordedAtUtc, userId, userName);
        entry.Apply(doneByName, cervicalOs, effacement, station, presentation, membranes, pelvis, caput, moulding, others);
        return entry;
    }

    public void Update(
        DateTime recordedAtUtc, Guid userId, string doneByName, string? cervicalOs, string? effacement, string? station,
        string? presentation, string? membranes, string? pelvis, string? caput, string? moulding, string? others)
    {
        BeginEdit(recordedAtUtc, userId);
        Apply(doneByName, cervicalOs, effacement, station, presentation, membranes, pelvis, caput, moulding, others);
    }

    private void Apply(
        string doneByName, string? cervicalOs, string? effacement, string? station, string? presentation,
        string? membranes, string? pelvis, string? caput, string? moulding, string? others)
    {
        DoneByName = doneByName.Trim();
        CervicalOs = Clean(cervicalOs);
        Effacement = Clean(effacement);
        Station = Clean(station);
        Presentation = Clean(presentation);
        Membranes = Clean(membranes);
        Pelvis = Clean(pelvis);
        Caput = Clean(caput);
        Moulding = Clean(moulding);
        Others = Clean(others);
    }

    private static string? Clean(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();
}

/// <summary>
/// ipd-clinical-flow (spec §3): one administration on the drug chart. MedicineId references the
/// Medicine master when picked from it (no FK — system medicines have no clinic); DrugName is a
/// snapshot so the chart never changes if the master entry is renamed.
/// </summary>
public class IpdMedicationChartEntry : IpdEntryBase
{
    public Guid? MedicineId { get; private set; }
    public string DrugName { get; private set; } = string.Empty;
    public string? Dose { get; private set; }
    public string? Route { get; private set; }
    public string SisterName { get; private set; } = string.Empty;

    private IpdMedicationChartEntry() { }

    public static IpdMedicationChartEntry Create(
        Guid applicationId, Guid ipdRegistrationId, DateTime recordedAtUtc, Guid userId, string userName,
        Guid? medicineId, string drugName, string? dose, string? route, string sisterName)
    {
        var entry = new IpdMedicationChartEntry();
        entry.InitializeEntry(applicationId, ipdRegistrationId, recordedAtUtc, userId, userName);
        entry.Apply(medicineId, drugName, dose, route, sisterName);
        return entry;
    }

    public void Update(DateTime recordedAtUtc, Guid userId, Guid? medicineId, string drugName, string? dose, string? route, string sisterName)
    {
        BeginEdit(recordedAtUtc, userId);
        Apply(medicineId, drugName, dose, route, sisterName);
    }

    private void Apply(Guid? medicineId, string drugName, string? dose, string? route, string sisterName)
    {
        MedicineId = medicineId;
        DrugName = drugName.Trim();
        Dose = string.IsNullOrWhiteSpace(dose) ? null : dose.Trim();
        Route = string.IsNullOrWhiteSpace(route) ? null : route.Trim();
        SisterName = sisterName.Trim();
    }
}

/// <summary>
/// ipd-clinical-flow (spec §3/§9.1): ONE test value. Values entered together share a ResultSetId
/// and are edited/deleted as a set (a replace soft-deletes the old rows and adds new ones).
/// </summary>
public class IpdLabResult : IpdEntryBase
{
    public Guid ResultSetId { get; private set; }
    public LabTestCode TestCode { get; private set; }
    public string? TestName { get; private set; }
    public string Value { get; private set; } = string.Empty;
    public string? Unit { get; private set; }

    private IpdLabResult() { }

    public static IpdLabResult Create(
        Guid applicationId, Guid ipdRegistrationId, DateTime recordedAtUtc, Guid userId, string userName,
        Guid resultSetId, LabTestCode testCode, string? testName, string value, string? unit)
    {
        var entry = new IpdLabResult();
        entry.InitializeEntry(applicationId, ipdRegistrationId, recordedAtUtc, userId, userName);
        entry.ResultSetId = resultSetId;
        entry.TestCode = testCode;
        entry.TestName = string.IsNullOrWhiteSpace(testName) ? null : testName.Trim();
        entry.Value = value.Trim();
        entry.Unit = string.IsNullOrWhiteSpace(unit) ? null : unit.Trim();
        return entry;
    }
}

/// <summary>ipd-clinical-flow (spec §3): procedure (OT) record — procedures, surgeons, assistants, anaesthetists and notes.</summary>
public class IpdProcedureRecord : IpdEntryBase
{
    public const int MaxItemsPerList = 30;
    public const int MaxItems = 100;

    public static readonly IReadOnlySet<HistoryItemType> AllowedSections = new HashSet<HistoryItemType>
    {
        HistoryItemType.ProcedureDone,
        HistoryItemType.Surgeon,
        HistoryItemType.Assistant,
        HistoryItemType.Anaesthetist
    };

    private readonly List<IpdProcedureRecordItem> _items = [];

    public string? Notes { get; private set; }
    public IReadOnlyCollection<IpdProcedureRecordItem> Items => _items.AsReadOnly();

    private IpdProcedureRecord() { }

    public static IpdProcedureRecord Create(
        Guid applicationId, Guid ipdRegistrationId, DateTime recordedAtUtc, Guid userId, string userName,
        string? notes, IEnumerable<(HistoryItemType Section, string Value)> items)
    {
        var entry = new IpdProcedureRecord();
        entry.InitializeEntry(applicationId, ipdRegistrationId, recordedAtUtc, userId, userName);
        entry.Apply(notes, items);
        return entry;
    }

    public void Update(DateTime recordedAtUtc, Guid userId, string? notes, IEnumerable<(HistoryItemType Section, string Value)> items)
    {
        BeginEdit(recordedAtUtc, userId);
        Apply(notes, items);
    }

    private void Apply(string? notes, IEnumerable<(HistoryItemType Section, string Value)> items)
    {
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        var cleaned = ClinicalListItems.Clean(items, AllowedSections, MaxItemsPerList, MaxItems, "procedure record");
        if (!cleaned.Any(i => i.Section == HistoryItemType.ProcedureDone))
            throw new InvalidOperationException("Record at least one procedure.");

        _items.Clear();
        // D12: every child row carries the record's ApplicationId.
        _items.AddRange(cleaned.Select(i => IpdProcedureRecordItem.Create(ApplicationId, Id, i.Section, i.Value, i.SortOrder)));
    }
}

/// <summary>One value in one list of an <see cref="IpdProcedureRecord"/>. ApplicationId copied from the record (D12).</summary>
public class IpdProcedureRecordItem : BaseEntity
{
    public Guid ApplicationId { get; private set; }
    public Guid IpdProcedureRecordId { get; private set; }
    public HistoryItemType Section { get; private set; }
    public string Value { get; private set; } = string.Empty;
    public int SortOrder { get; private set; }

    private IpdProcedureRecordItem() { }

    internal static IpdProcedureRecordItem Create(Guid applicationId, Guid recordId, HistoryItemType section, string value, int sortOrder) => new()
    {
        Id = Guid.NewGuid(),
        ApplicationId = applicationId,
        IpdProcedureRecordId = recordId,
        Section = section,
        Value = value,
        SortOrder = sortOrder,
        CreatedAt = DateTime.UtcNow
    };
}
