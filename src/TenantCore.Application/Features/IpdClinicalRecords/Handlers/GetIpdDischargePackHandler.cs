using FluentValidation;
using MediatR;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdClinicalRecords.Queries;
using TenantCore.Application.Features.IpdNotes.Queries;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Exceptions;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Shared.Enums;

namespace TenantCore.Application.Features.IpdClinicalRecords.Handlers;

/// <summary>
/// Composes the pack from the existing (tenant-filtered, validated) list queries, so every
/// section obeys exactly the same rules as its own tab. Unselected sections are not queried.
/// </summary>
public sealed class GetIpdDischargePackHandler(
    ISender sender,
    IIpdRegistrationRepository registrationRepository,
    IIpdClinicalRecordRepository clinicalRecordRepository,
    IApplicationAccessValidator accessValidator)
    : IRequestHandler<GetIpdDischargePackQuery, IpdDischargePackDto>
{
    public async Task<IpdDischargePackDto> Handle(GetIpdDischargePackQuery request, CancellationToken cancellationToken)
    {
        if (!accessValidator.CanAccess(request.ApplicationId))
            throw new UnauthorizedAccessException("Access denied.");

        var registration = await registrationRepository.GetForClinicAsync(request.IpdRegistrationId, request.ApplicationId, cancellationToken)
            ?? throw new NotFoundException(nameof(IpdRegistration), request.IpdRegistrationId);

        var s = request.Sections;
        var (id, app, from, to) = (registration.Id, request.ApplicationId, request.FromUtc, request.ToUtc);
        bool Has(DischargePackSections section) => s.HasFlag(section);

        IpdDischargeCardDto? card = null;
        if (Has(DischargePackSections.Card) &&
            await clinicalRecordRepository.GetByRegistrationAsync(id, app, tracking: false, cancellationToken) is not null)
        {
            card = await sender.Send(new GetIpdDischargeCardQuery(id, app, null), cancellationToken);
        }

        return new IpdDischargePackDto(
            IpdRegistrationId: id,
            Sections: s,
            FromUtc: from,
            ToUtc: to,
            Card: card,
            ClinicalNotes: Has(DischargePackSections.ClinicalNotes) ? await sender.Send(new GetIpdClinicalNotesQuery(id, app, from, to), cancellationToken) : [],
            PvNotes: Has(DischargePackSections.PvNotes) ? await sender.Send(new GetIpdPvExaminationsQuery(id, app, from, to), cancellationToken) : [],
            NursingNotes: Has(DischargePackSections.NursingNotes) ? await sender.Send(new GetIpdNursingNotesQuery(id, app, from, to), cancellationToken) : [],
            TemperatureEntries: Has(DischargePackSections.TemperatureChart) ? await sender.Send(new GetIpdTemperatureEntriesQuery(id, app, from, to), cancellationToken) : [],
            MonitoringEntries: Has(DischargePackSections.MonitoringChart) ? await sender.Send(new GetIpdMonitoringEntriesQuery(id, app, from, to), cancellationToken) : [],
            DrugChart: Has(DischargePackSections.DrugChart) ? await sender.Send(new GetIpdMedicationChartEntriesQuery(id, app, from, to), cancellationToken) : [],
            Investigations: Has(DischargePackSections.Investigations) ? await sender.Send(new GetIpdLabResultSetsQuery(id, app, from, to), cancellationToken) : [],
            Procedures: Has(DischargePackSections.Procedures) ? await sender.Send(new GetIpdProcedureRecordsQuery(id, app, from, to), cancellationToken) : []);
    }
}

public sealed class GetIpdDischargePackQueryValidator : AbstractValidator<GetIpdDischargePackQuery>
{
    public GetIpdDischargePackQueryValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.Sections)
            .Must(s => s != DischargePackSections.None && (s & ~DischargePackSections.All) == 0)
            .WithMessage("Choose at least one valid section to print.");
        RuleFor(x => x)
            .Must(x => x.FromUtc is null || x.ToUtc is null || x.FromUtc < x.ToUtc)
            .WithMessage("The start of the range must be before its end.");
    }
}
