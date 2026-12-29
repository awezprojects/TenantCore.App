using FluentValidation;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdNotes.Commands;
using TenantCore.Application.Features.IpdNotes.Common;
using TenantCore.Application.Features.IpdNotes.Queries;
using TenantCore.Domain.Entities;
using TenantCore.Shared.Dtos.IpdClinical;
using static TenantCore.Application.Features.IpdNotes.Validators.IpdNoteValidationRules;

namespace TenantCore.Application.Features.IpdNotes.Validators;

// ── Field rules, shared by each type's Create and Update validator ─────────────

public sealed class SaveIpdClinicalNoteRequestValidator : AbstractValidator<SaveIpdClinicalNoteRequest>
{
    public SaveIpdClinicalNoteRequestValidator()
    {
        RuleFor(x => x.RecordedAt).NotEmpty();
        RuleFor(x => x.SeenByDoctorName).StaffName("Doctor who saw the case");
        RuleFor(x => x.GeneralCondition).ClinicalText(256, "General condition");
        RuleFor(x => x.Cvs).ClinicalText(256, "CVS");
        RuleFor(x => x.Rs).ClinicalText(256, "RS");
        RuleFor(x => x.TemperatureF).TemperatureF();
        RuleFor(x => x.PulsePerMin).Pulse();
        RuleFor(x => x.BpSystolic).Systolic();
        RuleFor(x => x.BpDiastolic).Diastolic();
        RuleFor(x => x.Spo2Percent).Spo2();
        RuleFor(x => x)
            .Must(x => DiastolicBelowSystolic(x.BpSystolic, x.BpDiastolic))
            .WithMessage("Diastolic BP must be lower than systolic BP.")
            .Must(HasAnyFinding)
            .WithMessage("Record at least one vital, finding or list item.");

        RuleFor(x => x.Items).NotNull();
        RuleFor(x => x.Items)
            .Must(items => items.Count <= IpdClinicalNote.MaxItems)
            .WithMessage($"A progress note can hold at most {IpdClinicalNote.MaxItems} items.")
            .Must(items => items.GroupBy(i => i.Section).All(g => g.Count() <= IpdClinicalNote.MaxItemsPerList))
            .WithMessage($"A list can hold at most {IpdClinicalNote.MaxItemsPerList} items.")
            .When(x => x.Items is not null);
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.Section)
                .IsInEnum()
                .Must(s => IpdClinicalNote.AllowedSections.Contains(s))
                .WithMessage("This list is not part of a progress note.");
            item.RuleFor(i => i.Value).ChipValue();
        }).When(x => x.Items is not null);
    }

    private static bool HasAnyFinding(SaveIpdClinicalNoteRequest x) =>
        !string.IsNullOrWhiteSpace(x.GeneralCondition) || !string.IsNullOrWhiteSpace(x.Cvs) || !string.IsNullOrWhiteSpace(x.Rs) ||
        x.TemperatureF is not null || x.PulsePerMin is not null || x.BpSystolic is not null || x.BpDiastolic is not null ||
        x.Spo2Percent is not null || (x.Items?.Any(i => !string.IsNullOrWhiteSpace(i.Value)) ?? false);
}

public sealed class SaveIpdNursingNoteRequestValidator : AbstractValidator<SaveIpdNursingNoteRequest>
{
    public const int NoteMaxLength = 2000;

    public SaveIpdNursingNoteRequestValidator()
    {
        RuleFor(x => x.RecordedAt).NotEmpty();
        RuleFor(x => x.SisterName).StaffName("Sister");
        RuleFor(x => x.Note).RequiredClinicalText(NoteMaxLength, "Note");
    }
}

public sealed class SaveIpdTemperatureEntryRequestValidator : AbstractValidator<SaveIpdTemperatureEntryRequest>
{
    public SaveIpdTemperatureEntryRequestValidator()
    {
        RuleFor(x => x.RecordedAt).NotEmpty();
        RuleFor(x => x.SisterName).StaffName("Sister");
        RuleFor(x => x.TemperatureF)
            .InclusiveBetween(MinTemperatureF, MaxTemperatureF)
            .WithMessage($"Temperature must be between {MinTemperatureF} and {MaxTemperatureF} °F.");
    }
}

public sealed class SaveIpdMonitoringEntryRequestValidator : AbstractValidator<SaveIpdMonitoringEntryRequest>
{
    public SaveIpdMonitoringEntryRequestValidator()
    {
        RuleFor(x => x.RecordedAt).NotEmpty();
        RuleFor(x => x.SisterName).StaffName("Sister");
        RuleFor(x => x.BpSystolic).Systolic();
        RuleFor(x => x.BpDiastolic).Diastolic();
        RuleFor(x => x.PulsePerMin).Pulse();
        RuleFor(x => x.Spo2Percent).Spo2();
        RuleFor(x => x.UrineOutputMl).InclusiveBetween(MinUrineOutputMl, MaxUrineOutputMl)
            .WithMessage($"Urine output must be between {MinUrineOutputMl} and {MaxUrineOutputMl} ml.");
        RuleFor(x => x.Bleeding)
            .MaximumLength(100)
            .Must(SafeTextValidationRules.IsSafeText).WithMessage("Bleeding contains characters that are not allowed.");
        RuleFor(x => x.Other).ClinicalText(500, "Other");
        RuleFor(x => x)
            .Must(x => DiastolicBelowSystolic(x.BpSystolic, x.BpDiastolic))
            .WithMessage("Diastolic BP must be lower than systolic BP.")
            .Must(x => x.BpSystolic is not null || x.BpDiastolic is not null || x.PulsePerMin is not null ||
                       !string.IsNullOrWhiteSpace(x.Bleeding) || x.UrineOutputMl is not null ||
                       x.Spo2Percent is not null || !string.IsNullOrWhiteSpace(x.Other))
            .WithMessage("Record at least one measurement.");
    }
}

// ── Command / query validators (ids + the shared field rules) ──────────────────

public sealed class CreateIpdClinicalNoteCommandValidator : AbstractValidator<CreateIpdClinicalNoteCommand>
{
    public CreateIpdClinicalNoteCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new SaveIpdClinicalNoteRequestValidator());
    }
}

public sealed class UpdateIpdClinicalNoteCommandValidator : AbstractValidator<UpdateIpdClinicalNoteCommand>
{
    public UpdateIpdClinicalNoteCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty();
        RuleFor(x => x.NoteId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new SaveIpdClinicalNoteRequestValidator());
    }
}

public sealed class CreateIpdNursingNoteCommandValidator : AbstractValidator<CreateIpdNursingNoteCommand>
{
    public CreateIpdNursingNoteCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new SaveIpdNursingNoteRequestValidator());
    }
}

public sealed class UpdateIpdNursingNoteCommandValidator : AbstractValidator<UpdateIpdNursingNoteCommand>
{
    public UpdateIpdNursingNoteCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty();
        RuleFor(x => x.NoteId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new SaveIpdNursingNoteRequestValidator());
    }
}

public sealed class CreateIpdTemperatureEntryCommandValidator : AbstractValidator<CreateIpdTemperatureEntryCommand>
{
    public CreateIpdTemperatureEntryCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new SaveIpdTemperatureEntryRequestValidator());
    }
}

public sealed class UpdateIpdTemperatureEntryCommandValidator : AbstractValidator<UpdateIpdTemperatureEntryCommand>
{
    public UpdateIpdTemperatureEntryCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty();
        RuleFor(x => x.NoteId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new SaveIpdTemperatureEntryRequestValidator());
    }
}

public sealed class CreateIpdMonitoringEntryCommandValidator : AbstractValidator<CreateIpdMonitoringEntryCommand>
{
    public CreateIpdMonitoringEntryCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new SaveIpdMonitoringEntryRequestValidator());
    }
}

public sealed class UpdateIpdMonitoringEntryCommandValidator : AbstractValidator<UpdateIpdMonitoringEntryCommand>
{
    public UpdateIpdMonitoringEntryCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty();
        RuleFor(x => x.NoteId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new SaveIpdMonitoringEntryRequestValidator());
    }
}

/// <summary>Shared id rules for every soft-delete command (one validator per concrete command type below).</summary>
public abstract class IpdEntryDeleteCommandValidatorBase<T> : AbstractValidator<T> where T : IIpdEntryDeleteCommand
{
    protected IpdEntryDeleteCommandValidatorBase()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty();
        RuleFor(x => x.NoteId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
    }
}

public sealed class DeleteIpdClinicalNoteCommandValidator : IpdEntryDeleteCommandValidatorBase<DeleteIpdClinicalNoteCommand>;
public sealed class DeleteIpdNursingNoteCommandValidator : IpdEntryDeleteCommandValidatorBase<DeleteIpdNursingNoteCommand>;
public sealed class DeleteIpdTemperatureEntryCommandValidator : IpdEntryDeleteCommandValidatorBase<DeleteIpdTemperatureEntryCommand>;
public sealed class DeleteIpdMonitoringEntryCommandValidator : IpdEntryDeleteCommandValidatorBase<DeleteIpdMonitoringEntryCommand>;

/// <summary>Shared rules for every list query: ids, and a well-formed optional window.</summary>
public abstract class IpdEntryListQueryValidatorBase<T> : AbstractValidator<T> where T : IIpdEntryListQuery
{
    protected IpdEntryListQueryValidatorBase()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x)
            .Must(x => x.FromUtc is null || x.ToUtc is null || x.FromUtc < x.ToUtc)
            .WithMessage("The start of the range must be before its end.");
    }
}

public sealed class GetIpdClinicalNotesQueryValidator : IpdEntryListQueryValidatorBase<GetIpdClinicalNotesQuery>;
public sealed class GetIpdNursingNotesQueryValidator : IpdEntryListQueryValidatorBase<GetIpdNursingNotesQuery>;
public sealed class GetIpdTemperatureEntriesQueryValidator : IpdEntryListQueryValidatorBase<GetIpdTemperatureEntriesQuery>;
public sealed class GetIpdMonitoringEntriesQueryValidator : IpdEntryListQueryValidatorBase<GetIpdMonitoringEntriesQuery>;
