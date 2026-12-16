using FluentValidation;
using TenantCore.Application.Common;
using TenantCore.Application.Features.HistoryLookupItems.Commands;

namespace TenantCore.Application.Features.HistoryLookupItems.Validators;

public sealed class AddHistoryLookupItemCommandValidator : AbstractValidator<AddHistoryLookupItemCommand>
{
    // ipd-clinical-flow D8: was 3, which rejected common clinical values such as "Hb", "BP", "RS".
    public const int MinLength = 2;
    public const int MaxLength = 256;

    public AddHistoryLookupItemCommandValidator()
    {
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Value)
            .NotNull()
            .Must(v => v.Trim().Length is >= MinLength and <= MaxLength)
            .WithMessage($"Value must be between {MinLength} and {MaxLength} characters.")
            // ADR-010 §3 — the master list feeds every clinical record and print, so it gets
            // the same free-text safety as any other clinical text.
            .Must(HtmlSanitizationRules.HasNoScriptInjection).WithMessage("Value must not contain script or HTML markup.")
            // DEF-IPDC-08: plain tags such as <b>x</b> were accepted and saved to the list.
            .Must(HtmlSanitizationRules.HasNoHtmlTagMarkup).WithMessage("Value must not contain script or HTML markup.")
            .Must(HtmlSanitizationRules.HasNoLinks).WithMessage("Value must not contain links.");
    }
}
