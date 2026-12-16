using FluentValidation;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdClinicalRecords.Commands;

namespace TenantCore.Application.Features.IpdClinicalRecords.Validators;

public sealed class AddIpdClinicalRecordAddendumCommandValidator : AbstractValidator<AddIpdClinicalRecordAddendumCommand>
{
    public const int TextMaxLength = 2000;

    public AddIpdClinicalRecordAddendumCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Text)
            .NotEmpty()
            .Must(t => t.Trim().Length <= TextMaxLength).WithMessage($"Addendum must be at most {TextMaxLength} characters.")
            .Must(HtmlSanitizationRules.HasNoScriptInjection).WithMessage("Addendum must not contain script or HTML markup.")
            .Must(HtmlSanitizationRules.HasNoLinks).WithMessage("Addendum must not contain links.");
    }
}
