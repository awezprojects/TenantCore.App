using System.Text.RegularExpressions;

namespace TenantCore.Web.Client.Helpers;

/// <summary>
/// ipd-clinical-flow (OBS-IPDC-02): how a lab value is shown next to its catalogue unit, used by
/// the Investigations panel, the discharge card and the discharge pack. Staff often type the unit
/// themselves ("2.1 lakh"), and appending the catalogue unit gave "2.1 lakh lakh/cumm". The unit is
/// now added only when the typed value does not already carry it: the whole unit ("u/l"), or the
/// unit's first word as a word of its own ("lakh", "sec", "g"), so "Negative" never counts as "g".
/// </summary>
public static class LabValueText
{
    public static string Format(string? value, string? unit)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var text = value.Trim();
        if (string.IsNullOrWhiteSpace(unit)) return text;

        var unitText = unit.Trim();
        if (text.Contains(unitText, StringComparison.OrdinalIgnoreCase)) return text;

        var firstWord = unitText.Split(['/', ' '], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        var hasFirstWord = firstWord is not null && Regex.IsMatch(
            text, $"(?<![A-Za-z]){Regex.Escape(firstWord)}(?![A-Za-z])", RegexOptions.IgnoreCase);

        return hasFirstWord ? text : $"{text} {unitText}";
    }
}
