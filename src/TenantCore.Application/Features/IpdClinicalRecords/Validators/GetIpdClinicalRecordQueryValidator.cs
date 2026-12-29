using FluentValidation;
using TenantCore.Application.Features.IpdClinicalRecords.Queries;

namespace TenantCore.Application.Features.IpdClinicalRecords.Validators;

public sealed class GetIpdClinicalRecordQueryValidator : AbstractValidator<GetIpdClinicalRecordQuery>
{
    public GetIpdClinicalRecordQueryValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
    }
}
