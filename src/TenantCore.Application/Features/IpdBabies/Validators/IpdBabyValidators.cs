using FluentValidation;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdBabies.Commands;
using TenantCore.Application.Features.IpdBabies.Queries;
using TenantCore.Shared.Enums;

namespace TenantCore.Application.Features.IpdBabies.Validators;

public static class IpdBabyValidationRules
{
    public const int MinWeightGrams = 300;
    public const int MaxWeightGrams = 6500;
    public const int MctsMaxLength = 20;
    public const int VoidReasonMaxLength = 250;

    // Spec §5: "Male, Female (required)".
    public static bool IsAllowedSex(Gender sex) => sex is Gender.Male or Gender.Female;
}

public sealed class CreateIpdBabyRecordCommandValidator : AbstractValidator<CreateIpdBabyRecordCommand>
{
    public CreateIpdBabyRecordCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request.Sex).Must(IpdBabyValidationRules.IsAllowedSex).WithMessage("Sex must be Male or Female.");
            RuleFor(x => x.Request.BirthDateTime).NotEmpty();
            RuleFor(x => x.Request.WeightGrams)
                .InclusiveBetween(IpdBabyValidationRules.MinWeightGrams, IpdBabyValidationRules.MaxWeightGrams)
                .WithMessage($"Birth weight must be between {IpdBabyValidationRules.MinWeightGrams} and {IpdBabyValidationRules.MaxWeightGrams} grams.");
            RuleFor(x => x.Request.ModeOfBirth).IsInEnum();
            RuleFor(x => x.Request.MctsNumber)
                .MaximumLength(IpdBabyValidationRules.MctsMaxLength)
                .Must(NumericValidationRules.IsDigitsOnly).WithMessage("MCTS number may contain digits only.")
                .When(x => !string.IsNullOrWhiteSpace(x.Request.MctsNumber));
        });
    }
}

public sealed class UpdateIpdBabyRecordCommandValidator : AbstractValidator<UpdateIpdBabyRecordCommand>
{
    public UpdateIpdBabyRecordCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty();
        RuleFor(x => x.BabyId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Request).NotNull();
        When(x => x.Request is not null, () =>
        {
            RuleFor(x => x.Request.Sex).Must(IpdBabyValidationRules.IsAllowedSex).WithMessage("Sex must be Male or Female.");
            RuleFor(x => x.Request.BirthDateTime).NotEmpty();
            RuleFor(x => x.Request.WeightGrams)
                .InclusiveBetween(IpdBabyValidationRules.MinWeightGrams, IpdBabyValidationRules.MaxWeightGrams)
                .WithMessage($"Birth weight must be between {IpdBabyValidationRules.MinWeightGrams} and {IpdBabyValidationRules.MaxWeightGrams} grams.");
            RuleFor(x => x.Request.ModeOfBirth).IsInEnum();
            RuleFor(x => x.Request.MctsNumber)
                .MaximumLength(IpdBabyValidationRules.MctsMaxLength)
                .Must(NumericValidationRules.IsDigitsOnly).WithMessage("MCTS number may contain digits only.")
                .When(x => !string.IsNullOrWhiteSpace(x.Request.MctsNumber));
        });
    }
}

public sealed class DeleteIpdBabyRecordCommandValidator : AbstractValidator<DeleteIpdBabyRecordCommand>
{
    public DeleteIpdBabyRecordCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty();
        RuleFor(x => x.BabyId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
    }
}

public sealed class IssueBirthCertificateCommandValidator : AbstractValidator<IssueBirthCertificateCommand>
{
    public IssueBirthCertificateCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty();
        RuleFor(x => x.BabyId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
    }
}

public sealed class VoidBirthCertificateCommandValidator : AbstractValidator<VoidBirthCertificateCommand>
{
    public VoidBirthCertificateCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty();
        RuleFor(x => x.BabyId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("Give a reason for voiding the certificate.")
            .Must(r => r.Trim().Length <= IpdBabyValidationRules.VoidReasonMaxLength)
                .WithMessage($"The reason must be at most {IpdBabyValidationRules.VoidReasonMaxLength} characters.")
            .Must(HtmlSanitizationRules.HasNoScriptInjection).WithMessage("The reason must not contain script or HTML markup.")
            // DEF-IPDC-08: plain tags such as <b>x</b> were accepted (204).
            .Must(HtmlSanitizationRules.HasNoHtmlTagMarkup).WithMessage("The reason must not contain script or HTML markup.")
            .Must(HtmlSanitizationRules.HasNoLinks).WithMessage("The reason must not contain links.");
    }
}

public sealed class GetIpdBabyRecordsQueryValidator : AbstractValidator<GetIpdBabyRecordsQuery>
{
    public GetIpdBabyRecordsQueryValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
    }
}
