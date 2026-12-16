using TenantCore.Domain.Common;

namespace TenantCore.Domain.Entities;

/// <summary>ipd-clinical-flow (spec §3): a sister's nurse note or procedure note.</summary>
public class IpdNursingNote : IpdEntryBase
{
    public string SisterName { get; private set; } = string.Empty;
    public string Note { get; private set; } = string.Empty;

    private IpdNursingNote() { }

    public static IpdNursingNote Create(
        Guid applicationId, Guid ipdRegistrationId, DateTime recordedAtUtc, Guid userId, string userName,
        string sisterName, string note)
    {
        var entry = new IpdNursingNote();
        entry.InitializeEntry(applicationId, ipdRegistrationId, recordedAtUtc, userId, userName);
        entry.SisterName = sisterName.Trim();
        entry.Note = note.Trim();
        return entry;
    }

    public void Update(DateTime recordedAtUtc, Guid userId, string sisterName, string note)
    {
        BeginEdit(recordedAtUtc, userId);
        SisterName = sisterName.Trim();
        Note = note.Trim();
    }
}

/// <summary>
/// ipd-clinical-flow (spec §3): one reading on the temperature chart (°F, Q2). Kept separate
/// from the monitoring chart — confirmed decision: two charts, as in the nursing app.
/// </summary>
public class IpdTemperatureEntry : IpdEntryBase
{
    public string SisterName { get; private set; } = string.Empty;
    public decimal TemperatureF { get; private set; }

    private IpdTemperatureEntry() { }

    public static IpdTemperatureEntry Create(
        Guid applicationId, Guid ipdRegistrationId, DateTime recordedAtUtc, Guid userId, string userName,
        string sisterName, decimal temperatureF)
    {
        var entry = new IpdTemperatureEntry();
        entry.InitializeEntry(applicationId, ipdRegistrationId, recordedAtUtc, userId, userName);
        entry.SisterName = sisterName.Trim();
        entry.TemperatureF = temperatureF;
        return entry;
    }

    public void Update(DateTime recordedAtUtc, Guid userId, string sisterName, decimal temperatureF)
    {
        BeginEdit(recordedAtUtc, userId);
        SisterName = sisterName.Trim();
        TemperatureF = temperatureF;
    }
}

/// <summary>ipd-clinical-flow (spec §3): one row on the sister's monitoring chart.</summary>
public class IpdMonitoringEntry : IpdEntryBase
{
    public string SisterName { get; private set; } = string.Empty;
    public int? BpSystolic { get; private set; }
    public int? BpDiastolic { get; private set; }
    public int? PulsePerMin { get; private set; }
    public string? Bleeding { get; private set; }
    public int? UrineOutputMl { get; private set; }
    public int? Spo2Percent { get; private set; }
    public string? Other { get; private set; }

    private IpdMonitoringEntry() { }

    public static IpdMonitoringEntry Create(
        Guid applicationId, Guid ipdRegistrationId, DateTime recordedAtUtc, Guid userId, string userName,
        string sisterName, int? bpSystolic, int? bpDiastolic, int? pulsePerMin, string? bleeding,
        int? urineOutputMl, int? spo2Percent, string? other)
    {
        var entry = new IpdMonitoringEntry();
        entry.InitializeEntry(applicationId, ipdRegistrationId, recordedAtUtc, userId, userName);
        entry.Apply(sisterName, bpSystolic, bpDiastolic, pulsePerMin, bleeding, urineOutputMl, spo2Percent, other);
        return entry;
    }

    public void Update(
        DateTime recordedAtUtc, Guid userId, string sisterName, int? bpSystolic, int? bpDiastolic, int? pulsePerMin,
        string? bleeding, int? urineOutputMl, int? spo2Percent, string? other)
    {
        BeginEdit(recordedAtUtc, userId);
        Apply(sisterName, bpSystolic, bpDiastolic, pulsePerMin, bleeding, urineOutputMl, spo2Percent, other);
    }

    private void Apply(
        string sisterName, int? bpSystolic, int? bpDiastolic, int? pulsePerMin, string? bleeding,
        int? urineOutputMl, int? spo2Percent, string? other)
    {
        SisterName = sisterName.Trim();
        BpSystolic = bpSystolic;
        BpDiastolic = bpDiastolic;
        PulsePerMin = pulsePerMin;
        Bleeding = string.IsNullOrWhiteSpace(bleeding) ? null : bleeding.Trim();
        UrineOutputMl = urineOutputMl;
        Spo2Percent = spo2Percent;
        Other = string.IsNullOrWhiteSpace(other) ? null : other.Trim();
    }
}
