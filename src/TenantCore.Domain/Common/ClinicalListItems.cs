using TenantCore.Shared.Enums;

namespace TenantCore.Domain.Common;

/// <summary>
/// ipd-clinical-flow: the one rule set for every "pick from the master list" field (clinical
/// record sections, progress-note lists, procedure lists). Values are trimmed, blanks dropped,
/// case-insensitive duplicates inside a section removed (first kept), and sort order is the
/// position inside the section.
/// </summary>
public static class ClinicalListItems
{
    public const int DefaultMaxPerSection = 30;

    public static IReadOnlyList<(HistoryItemType Section, string Value, int SortOrder)> Clean(
        IEnumerable<(HistoryItemType Section, string Value)> items,
        IReadOnlySet<HistoryItemType> allowedSections,
        int maxPerSection,
        int maxTotal,
        string ownerLabel)
    {
        var cleaned = new List<(HistoryItemType, string, int)>();
        foreach (var group in items
                     .Select(i => (i.Section, Value: i.Value?.Trim() ?? string.Empty))
                     .Where(i => i.Value.Length > 0)
                     .GroupBy(i => i.Section))
        {
            if (!allowedSections.Contains(group.Key))
                throw new InvalidOperationException($"'{group.Key}' is not a list on the {ownerLabel}.");

            var distinct = group.Select(i => i.Value).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (distinct.Count > maxPerSection)
                throw new InvalidOperationException($"A list can hold at most {maxPerSection} items.");

            cleaned.AddRange(distinct.Select((value, index) => (group.Key, value, index)));
        }

        if (cleaned.Count > maxTotal)
            throw new InvalidOperationException($"The {ownerLabel} can hold at most {maxTotal} items.");

        return cleaned;
    }
}
