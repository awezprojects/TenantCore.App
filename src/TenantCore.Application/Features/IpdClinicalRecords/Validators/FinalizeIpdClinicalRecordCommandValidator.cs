using FluentValidation;
using TenantCore.Application.Features.IpdClinicalRecords.Commands;

namespace TenantCore.Application.Features.IpdClinicalRecords.Validators;

public sealed class FinalizeIpdClinicalRecordCommandValidator : AbstractValidator<FinalizeIpdClinicalRecordCommand>
{
    public FinalizeIpdClinicalRecordCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.RowVersion)
            .NotEmpty().WithMessage("Save the clinical record before finalizing it.")
            .Must(BeBase64).WithMessage("RowVersion is not valid.");
    }

    private static bool BeBase64(string? value)
    {
        if (string.IsNullOrEmpty(value)) return false;
        var buffer = new Span<byte>(new byte[value.Length]);
        return Convert.TryFromBase64String(value, buffer, out _);
    }
}
