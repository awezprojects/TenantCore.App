using TenantCore.Shared.Dtos;
using TenantCore.Shared.Enums;
using TenantCore.Web.Client.Clients;

namespace TenantCore.Web.Client.Pages.Ipd.Clinical;

/// <summary>
/// ipd-clinical-flow: what every Notes panel needs, built once by the IPD Clinical page and shared
/// (the staff directory and master lists are fetched once per page, not once per panel — rule 7).
/// </summary>
public sealed class IpdNotesContext
{
    public required Guid IpdRegistrationId { get; init; }
    public required IpdRegistrationDto Registration { get; init; }

    /// <summary>Doctor-written notes (mirrors RequireClinical).</summary>
    public required bool CanWriteDoctorNotes { get; init; }

    /// <summary>Nursing notes, vitals, drug chart (mirrors RequireNursing).</summary>
    public required bool CanWriteNursingNotes { get; init; }

    /// <summary>Clinical record finalized, or admission cancelled — everything read-only (D6).</summary>
    public required bool Locked { get; init; }

    public required List<HistoryLookupItemDto> Lookups { get; init; }
    public required IReadOnlyList<string> DoctorNames { get; init; }
    public required IReadOnlyList<string> NurseNames { get; init; }
    public required string CurrentUserName { get; init; }

    public bool DoctorCanWrite => CanWriteDoctorNotes && !Locked;
    public bool NurseCanWrite => CanWriteNursingNotes && !Locked;

    public IEnumerable<string> Suggestions(HistoryItemType type) =>
        Lookups.Where(l => l.Type == type).Select(l => l.Value);

    /// <summary>Sisters: nursing staff on the roster plus the clinic's Sister master list.</summary>
    public IEnumerable<string> SisterSuggestions() =>
        NurseNames.Concat(Suggestions(HistoryItemType.Sister)).Distinct(StringComparer.OrdinalIgnoreCase).Order();

    public IEnumerable<string> DoctorSuggestions() =>
        DoctorNames.Distinct(StringComparer.OrdinalIgnoreCase).Order();

    /// <summary>
    /// Spec: "free text that is added to the master for next time". Best effort, after a
    /// successful save only — never blocks or undoes the save it follows.
    /// </summary>
    public async Task RememberAsync(IObstetricApiClient client, HistoryItemType type, string? value)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length < 2) return;
        if (Lookups.Any(l => l.Type == type && string.Equals(l.Value, trimmed, StringComparison.OrdinalIgnoreCase))) return;
        if (type == HistoryItemType.Sister && NurseNames.Contains(trimmed, StringComparer.OrdinalIgnoreCase)) return;

        var response = await client.AddHistoryLookupItemAsync(new AddHistoryLookupItemDto(type, trimmed));
        if (response.Success && response.Data is not null) Lookups.Add(response.Data);
    }

    public static DateTime ToLocalInput(DateTime utc) =>
        DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime();

    /// <summary>"Now", rounded down to the minute, for a new entry's time field.</summary>
    public static DateTime NowLocalForInput()
    {
        var now = DateTime.Now;
        return new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, DateTimeKind.Local);
    }
}
