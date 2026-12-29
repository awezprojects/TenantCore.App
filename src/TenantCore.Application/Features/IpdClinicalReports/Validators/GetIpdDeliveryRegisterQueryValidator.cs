using FluentValidation;
using TenantCore.Application.Features.IpdClinicalReports.Queries;

namespace TenantCore.Application.Features.IpdClinicalReports.Validators;

public sealed class GetIpdDeliveryRegisterQueryValidator : AbstractValidator<GetIpdDeliveryRegisterQuery>
{
    public GetIpdDeliveryRegisterQueryValidator()
    {
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.FromUtc).NotEmpty();
        RuleFor(x => x.ToUtc).NotEmpty();
        RuleFor(x => x)
            .Must(x => x.FromUtc < x.ToUtc).WithMessage("The start date must be before the end date.")
            .Must(x => (x.ToUtc - x.FromUtc).TotalDays <= GetIpdAdmissionRegisterQueryValidator.MaxRangeDays)
            .WithMessage($"Choose a range of at most {GetIpdAdmissionRegisterQueryValidator.MaxRangeDays} days.");
    }
}
