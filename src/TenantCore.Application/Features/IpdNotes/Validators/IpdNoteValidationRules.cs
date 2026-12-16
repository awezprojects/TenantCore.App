using FluentValidation;
using TenantCore.Application.Common;

namespace TenantCore.Application.Features.IpdNotes.Validators;

/// <summary>
/// ipd-clinical-flow: the shared field rules of every IPD note validator (ADR-010 §3). Clinical
/// text and staff names that may carry titles ("Dr.", "Sr.") use the HTML-sanitisation helpers —
/// SafeText rejects clinical punctuation (&amp;, %, :) and NameValidationRules rejects dots.
/// Messages never echo the entered value.
/// </summary>
public static class IpdNoteValidationRules
{
    // Vital ranges (temperature in °F — Q2).
    public const decimal MinTemperatureF = 90.0m;
    public const decimal MaxTemperatureF = 110.0m;
    public const int MinPulse = 20, MaxPulse = 250;
    public const int MinSystolic = 50, MaxSystolic = 260;
    public const int MinDiastolic = 20, MaxDiastolic = 160;
    public const int MinSpo2 = 50, MaxSpo2 = 100;
    public const int MinUrineOutputMl = 0, MaxUrineOutputMl = 5000;

    public const int StaffNameMaxLength = 150;
    public const int ListValueMaxLength = 256;

    public static IRuleBuilderOptions<T, string?> ClinicalText<T>(this IRuleBuilder<T, string?> rule, int maxLength, string label)
        => rule
            .MaximumLength(maxLength).WithMessage($"{label} must be at most {maxLength} characters.")
            .Must(HtmlSanitizationRules.HasNoScriptInjection).WithMessage($"{label} must not contain script or HTML markup.")
            .Must(HtmlSanitizationRules.HasNoLinks).WithMessage($"{label} must not contain links.");

    public static IRuleBuilderOptions<T, string?> RequiredClinicalText<T>(this IRuleBuilder<T, string?> rule, int maxLength, string label)
        => rule
            .NotEmpty().WithMessage($"{label} is required.")
            .ClinicalText(maxLength, label);

    public static IRuleBuilderOptions<T, string?> StaffName<T>(this IRuleBuilder<T, string?> rule, string label)
        => rule.RequiredClinicalText(StaffNameMaxLength, label);

    // OBS-IPDC-03: a chip value from a master list. Same 2-character minimum as the master list
    // itself (D8), so a value the chip field refuses is refused by the API as well.
    public static IRuleBuilderOptions<T, string?> ChipValue<T>(this IRuleBuilder<T, string?> rule)
        => rule.RequiredClinicalText(ListValueMaxLength, "Each item")
            .Must(v => v is null || v.Trim().Length >= HistoryLookupItems.Validators.AddHistoryLookupItemCommandValidator.MinLength)
            .WithMessage($"Each item must be at least {HistoryLookupItems.Validators.AddHistoryLookupItemCommandValidator.MinLength} characters.");

    public static IRuleBuilderOptions<T, decimal?> TemperatureF<T>(this IRuleBuilder<T, decimal?> rule)
        => rule.InclusiveBetween(MinTemperatureF, MaxTemperatureF)
            .WithMessage($"Temperature must be between {MinTemperatureF} and {MaxTemperatureF} °F.");

    public static IRuleBuilderOptions<T, int?> Pulse<T>(this IRuleBuilder<T, int?> rule)
        => rule.InclusiveBetween(MinPulse, MaxPulse).WithMessage($"Pulse must be between {MinPulse} and {MaxPulse} per minute.");

    public static IRuleBuilderOptions<T, int?> Systolic<T>(this IRuleBuilder<T, int?> rule)
        => rule.InclusiveBetween(MinSystolic, MaxSystolic).WithMessage($"Systolic BP must be between {MinSystolic} and {MaxSystolic}.");

    public static IRuleBuilderOptions<T, int?> Diastolic<T>(this IRuleBuilder<T, int?> rule)
        => rule.InclusiveBetween(MinDiastolic, MaxDiastolic).WithMessage($"Diastolic BP must be between {MinDiastolic} and {MaxDiastolic}.");

    public static IRuleBuilderOptions<T, int?> Spo2<T>(this IRuleBuilder<T, int?> rule)
        => rule.InclusiveBetween(MinSpo2, MaxSpo2).WithMessage($"SpO2 must be between {MinSpo2} and {MaxSpo2} %.");

    public static bool DiastolicBelowSystolic(int? systolic, int? diastolic)
        => systolic is null || diastolic is null || diastolic < systolic;
}
