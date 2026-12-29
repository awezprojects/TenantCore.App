using FluentValidation;
using TenantCore.Application.Common;
using TenantCore.Application.Features.HistoryLookupItems.Validators;
using TenantCore.Application.Features.IpdClinicalRecords.Commands;
using TenantCore.Domain.Entities;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Application.Features.IpdClinicalRecords.Validators;

public sealed class SaveIpdClinicalRecordCommandValidator : AbstractValidator<SaveIpdClinicalRecordCommand>
{
    public const int ItemValueMaxLength = 256;
    // Same minimum as the master list behind every chip field (D8), so the API and the UI agree.
    public const int ItemValueMinLength = AddHistoryLookupItemCommandValidator.MinLength;
    public const int MinEddDaysAfterLmp = 240;
    public const int MaxEddDaysAfterLmp = 300;

    public SaveIpdClinicalRecordCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Request).NotNull();

        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request.PatientAgeYears).InclusiveBetween(0, 120).When(x => x.Request.PatientAgeYears.HasValue);

            RuleFor(x => x.Request.RelativeName)
                .MaximumLength(150)
                .Must(NameValidationRules.IsValidName).WithMessage("Relative name may contain only letters, spaces, apostrophes and hyphens.")
                .When(x => !string.IsNullOrWhiteSpace(x.Request.RelativeName));

            RuleFor(x => x.Request.RelativeRelation)
                .MaximumLength(50)
                .Must(SafeTextValidationRules.IsSafeText).WithMessage("Relation contains characters that are not allowed.")
                .When(x => !string.IsNullOrWhiteSpace(x.Request.RelativeRelation));

            ClinicalText(RuleFor(x => x.Request.MenstrualHistory), 256, "Menstrual history");
            ClinicalText(RuleFor(x => x.Request.PostNatalPeriod), 256, "Post-natal period");
            ClinicalText(RuleFor(x => x.Request.DischargeType), 256, "Type of discharge");

            RuleFor(x => x.Request.Lmp!.Value)
                .Must(DateValidationRules.IsValidLmp).WithMessage("LMP must be a valid recent date, not in the future.")
                .When(x => x.Request.Lmp.HasValue);

            RuleFor(x => x.Request)
                .Must(r => IsEddWithinWindow(r.Lmp, r.EddByLmp)).WithMessage($"EDD by LMP must be {MinEddDaysAfterLmp}–{MaxEddDaysAfterLmp} days after the LMP.")
                .Must(r => IsEddWithinWindow(r.Lmp, r.EddByUsg)).WithMessage($"EDD by USG must be {MinEddDaysAfterLmp}–{MaxEddDaysAfterLmp} days after the LMP.");

            RuleFor(x => x.Request.RowVersion)
                .Must(BeBase64).WithMessage("RowVersion is not valid.")
                .When(x => !string.IsNullOrEmpty(x.Request.RowVersion));

            RuleFor(x => x.Request.Items)
                .NotNull()
                .Must(items => items.Count <= IpdClinicalRecord.MaxItems)
                    .WithMessage($"A clinical record can hold at most {IpdClinicalRecord.MaxItems} items.")
                .Must(items => items.GroupBy(i => i.Section).All(g => g.Count() <= IpdClinicalRecord.MaxItemsPerSection))
                    .WithMessage($"A section can hold at most {IpdClinicalRecord.MaxItemsPerSection} items.");

            RuleForEach(x => x.Request.Items).ChildRules(item =>
            {
                item.RuleFor(i => i.Section)
                    .IsInEnum()
                    .Must(s => IpdClinicalRecord.AllowedSections.Contains(s))
                    .WithMessage("This list is not part of the clinical record.");
                item.RuleFor(i => i.Value)
                    .NotEmpty()
                    // OBS-IPDC-03: the chip field refuses 1 character (D8); the API now does too.
                    .Must(v => v.Trim().Length >= ItemValueMinLength).WithMessage($"Each item must be at least {ItemValueMinLength} characters.")
                    .Must(v => v.Trim().Length <= ItemValueMaxLength).WithMessage($"Each item must be at most {ItemValueMaxLength} characters.")
                    .Must(HtmlSanitizationRules.HasNoScriptInjection).WithMessage("Items must not contain script or HTML markup.")
                    .Must(HtmlSanitizationRules.HasNoLinks).WithMessage("Items must not contain links.");
            }).When(x => x.Request.Items is not null);
        });
    }

    private static void ClinicalText(IRuleBuilderInitial<SaveIpdClinicalRecordCommand, string?> rule, int maxLength, string label)
        => rule
            .MaximumLength(maxLength)
            .Must(HtmlSanitizationRules.HasNoScriptInjection).WithMessage($"{label} must not contain script or HTML markup.")
            .Must(HtmlSanitizationRules.HasNoLinks).WithMessage($"{label} must not contain links.");

    private static bool IsEddWithinWindow(DateOnly? lmp, DateOnly? edd)
    {
        if (lmp is null || edd is null) return true;
        var days = edd.Value.DayNumber - lmp.Value.DayNumber;
        return days is >= MinEddDaysAfterLmp and <= MaxEddDaysAfterLmp;
    }

    private static bool BeBase64(string? value)
    {
        if (string.IsNullOrEmpty(value)) return true;
        var buffer = new Span<byte>(new byte[value.Length]);
        return Convert.TryFromBase64String(value, buffer, out _);
    }
}
