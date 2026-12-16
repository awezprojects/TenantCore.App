using FluentValidation;
using MediatR;
using TenantCore.Application.Common;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Shared.Enums;

namespace TenantCore.Application.Features.ClinicSettings;

// ipd-clinical-flow Q1: the clinic's default discharge-pack ticks. A dedicated command/query so
// the existing feature-flags update flow (billing, shift charging, cancel window) is untouched.

public sealed record GetDischargePackDefaultsQuery(Guid ApplicationId) : IRequest<DischargePackDefaultsDto>;

public sealed record UpdateDischargePackDefaultsCommand(Guid ApplicationId, DischargePackSections Sections)
    : IRequest<DischargePackDefaultsDto>, IBusinessAction, IActionLogContext
{
    public string ActionName => "Discharge Pack Defaults Update";
    public string? ActionLogContext => $"sections={(int)Sections}";
}

public sealed class GetDischargePackDefaultsHandler(IClinicFeatureFlagsRepository repository)
    : IRequestHandler<GetDischargePackDefaultsQuery, DischargePackDefaultsDto>
{
    public async Task<DischargePackDefaultsDto> Handle(GetDischargePackDefaultsQuery request, CancellationToken cancellationToken)
    {
        var flags = await repository.GetByApplicationAsync(request.ApplicationId, cancellationToken);
        return new DischargePackDefaultsDto(flags?.DischargePackDefaultSections ?? DischargePackSections.Default);
    }
}

public sealed class UpdateDischargePackDefaultsHandler(IClinicFeatureFlagsRepository repository)
    : IRequestHandler<UpdateDischargePackDefaultsCommand, DischargePackDefaultsDto>
{
    public async Task<DischargePackDefaultsDto> Handle(UpdateDischargePackDefaultsCommand request, CancellationToken cancellationToken)
    {
        var flags = await repository.GetByApplicationAsync(request.ApplicationId, cancellationToken);
        if (flags is null)
        {
            flags = ClinicFeatureFlags.Create(request.ApplicationId);
            flags.UpdateDischargePackDefaults(request.Sections);
            await repository.AddAsync(flags, cancellationToken);
        }
        else
        {
            flags.UpdateDischargePackDefaults(request.Sections);
            repository.Update(flags);
        }

        await repository.SaveChangesAsync(cancellationToken);
        return new DischargePackDefaultsDto(flags.DischargePackDefaultSections);
    }
}

public sealed class UpdateDischargePackDefaultsCommandValidator : AbstractValidator<UpdateDischargePackDefaultsCommand>
{
    public UpdateDischargePackDefaultsCommandValidator()
    {
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.Sections)
            .Must(s => (s & ~DischargePackSections.All) == 0)
            .WithMessage("Unknown discharge-pack section.");
    }
}
