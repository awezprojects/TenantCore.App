using FluentValidation;
using TenantCore.Application.Features.IpdClinicalReports.Queries;

namespace TenantCore.Application.Features.IpdClinicalReports.Validators;

public sealed class GetIpdAdmissionRegisterQueryValidator : AbstractValidator<GetIpdAdmissionRegisterQuery>
{
    public const int MaxRangeDays = 366;

    public GetIpdAdmissionRegisterQueryValidator()
    {
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.PatientId!.Value).NotEmpty().When(x => x.PatientId.HasValue);

        // A date range is required unless the caller asked for current admissions or for one
        // patient's history.
        When(x => !x.CurrentlyAdmitted && x.PatientId is null, () =>
        {
            RuleFor(x => x.FromUtc).NotNull().WithMessage("Choose a start date.");
            RuleFor(x => x.ToUtc).NotNull().WithMessage("Choose an end date.");
        });

        When(x => !x.CurrentlyAdmitted && x.FromUtc.HasValue && x.ToUtc.HasValue, () =>
        {
            RuleFor(x => x)
                .Must(x => x.FromUtc < x.ToUtc).WithMessage("The start date must be before the end date.")
                .Must(x => (x.ToUtc!.Value - x.FromUtc!.Value).TotalDays <= MaxRangeDays)
                    .WithMessage($"Choose a range of at most {MaxRangeDays} days.");
        });
    }
}
