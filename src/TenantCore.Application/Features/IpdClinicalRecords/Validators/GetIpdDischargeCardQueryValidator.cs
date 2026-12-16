using FluentValidation;
using TenantCore.Application.Features.IpdClinicalRecords.Queries;

namespace TenantCore.Application.Features.IpdClinicalRecords.Validators;

public sealed class GetIpdDischargeCardQueryValidator : AbstractValidator<GetIpdDischargeCardQuery>
{
    public GetIpdDischargeCardQueryValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.CardType!.Value).IsInEnum().When(x => x.CardType.HasValue);
    }
}
