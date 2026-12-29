using FluentValidation;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdNotes.Commands;
using TenantCore.Application.Features.IpdNotes.Queries;
using TenantCore.Domain.Entities;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Shared.Enums;
using static TenantCore.Application.Features.IpdNotes.Validators.IpdNoteValidationRules;

namespace TenantCore.Application.Features.IpdNotes.Validators;

// ── Field rules ────────────────────────────────────────────────────────────────

public sealed class SaveIpdPvExaminationRequestValidator : AbstractValidator<SaveIpdPvExaminationRequest>
{
    public SaveIpdPvExaminationRequestValidator()
    {
        RuleFor(x => x.RecordedAt).NotEmpty();
        RuleFor(x => x.DoneByName).StaffName("Done by");
        RuleFor(x => x.CervicalOs).ClinicalText(50, "Cervical os");
        RuleFor(x => x.Effacement).ClinicalText(50, "Effacement");
        RuleFor(x => x.Station).ClinicalText(50, "Station");
        RuleFor(x => x.Presentation).ClinicalText(50, "Presentation");
        RuleFor(x => x.Membranes).ClinicalText(100, "Membranes");
        RuleFor(x => x.Pelvis).ClinicalText(100, "Pelvis");
        RuleFor(x => x.Caput).ClinicalText(50, "Caput");
        RuleFor(x => x.Moulding).ClinicalText(50, "Moulding");
        RuleFor(x => x.Others).ClinicalText(1000, "Others");
        RuleFor(x => x)
            .Must(x => new[] { x.CervicalOs, x.Effacement, x.Station, x.Presentation, x.Membranes, x.Pelvis, x.Caput, x.Moulding, x.Others }
                .Any(v => !string.IsNullOrWhiteSpace(v)))
            .WithMessage("Record at least one finding.");
    }
}

public sealed class SaveIpdMedicationChartEntryRequestValidator : AbstractValidator<SaveIpdMedicationChartEntryRequest>
{
    public SaveIpdMedicationChartEntryRequestValidator()
    {
        RuleFor(x => x.RecordedAt).NotEmpty();
        RuleFor(x => x.MedicineId!.Value).NotEmpty().When(x => x.MedicineId.HasValue);
        RuleFor(x => x.DrugName).RequiredClinicalText(256, "Drug");
        RuleFor(x => x.Dose).ClinicalText(100, "Dose");
        RuleFor(x => x.Route)
            .MaximumLength(50)
            .Must(SafeTextValidationRules.IsSafeText).WithMessage("Route contains characters that are not allowed.");
        RuleFor(x => x.SisterName).StaffName("Sister");
    }
}

public sealed class SaveIpdProcedureRecordRequestValidator : AbstractValidator<SaveIpdProcedureRecordRequest>
{
    public SaveIpdProcedureRecordRequestValidator()
    {
        RuleFor(x => x.RecordedAt).NotEmpty();
        RuleFor(x => x.Notes).ClinicalText(4000, "Notes");
        RuleFor(x => x.Items).NotNull();
        RuleFor(x => x.Items)
            .Must(items => items.Any(i => i.Section == HistoryItemType.ProcedureDone && !string.IsNullOrWhiteSpace(i.Value)))
                .WithMessage("Record at least one procedure.")
            .Must(items => items.Count <= IpdProcedureRecord.MaxItems)
                .WithMessage($"A procedure record can hold at most {IpdProcedureRecord.MaxItems} items.")
            .Must(items => items.GroupBy(i => i.Section).All(g => g.Count() <= IpdProcedureRecord.MaxItemsPerList))
                .WithMessage($"A list can hold at most {IpdProcedureRecord.MaxItemsPerList} items.")
            .When(x => x.Items is not null);
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.Section)
                .IsInEnum()
                .Must(s => IpdProcedureRecord.AllowedSections.Contains(s))
                .WithMessage("This list is not part of a procedure record.");
            item.RuleFor(i => i.Value).ChipValue();
        }).When(x => x.Items is not null);
    }
}

public sealed class SaveIpdLabResultSetRequestValidator : AbstractValidator<SaveIpdLabResultSetRequest>
{
    public const int MaxValuesPerSet = 40;

    public SaveIpdLabResultSetRequestValidator()
    {
        RuleFor(x => x.RecordedAt).NotEmpty();
        RuleFor(x => x.Values).NotNull();
        RuleFor(x => x.Values)
            .Must(v => v.Any(i => !string.IsNullOrWhiteSpace(i.Value))).WithMessage("Enter at least one result.")
            .Must(v => v.Count <= MaxValuesPerSet).WithMessage($"A set can hold at most {MaxValuesPerSet} values.")
            // One value per catalogue test in a set; "Other" may repeat with different names.
            .Must(v => v.Where(i => i.TestCode != LabTestCode.Other).GroupBy(i => i.TestCode).All(g => g.Count() == 1))
                .WithMessage("Each test can appear only once in a set.")
            .When(x => x.Values is not null);
        RuleForEach(x => x.Values).ChildRules(v =>
        {
            v.RuleFor(i => i.TestCode).IsInEnum();
            v.RuleFor(i => i.Value).RequiredClinicalText(100, "Result");
            v.RuleFor(i => i.TestName)
                .NotEmpty().WithMessage("Name the test.")
                .When(i => i.TestCode == LabTestCode.Other);
            v.RuleFor(i => i.TestName).ClinicalText(100, "Test name");
        }).When(x => x.Values is not null);
    }
}

// ── Command validators ─────────────────────────────────────────────────────────

public sealed class CreateIpdPvExaminationCommandValidator : AbstractValidator<CreateIpdPvExaminationCommand>
{
    public CreateIpdPvExaminationCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty(); RuleFor(x => x.ApplicationId).NotEmpty(); RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new SaveIpdPvExaminationRequestValidator());
    }
}

public sealed class UpdateIpdPvExaminationCommandValidator : AbstractValidator<UpdateIpdPvExaminationCommand>
{
    public UpdateIpdPvExaminationCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty(); RuleFor(x => x.NoteId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty(); RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new SaveIpdPvExaminationRequestValidator());
    }
}

public sealed class CreateIpdMedicationChartEntryCommandValidator : AbstractValidator<CreateIpdMedicationChartEntryCommand>
{
    public CreateIpdMedicationChartEntryCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty(); RuleFor(x => x.ApplicationId).NotEmpty(); RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new SaveIpdMedicationChartEntryRequestValidator());
    }
}

public sealed class UpdateIpdMedicationChartEntryCommandValidator : AbstractValidator<UpdateIpdMedicationChartEntryCommand>
{
    public UpdateIpdMedicationChartEntryCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty(); RuleFor(x => x.NoteId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty(); RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new SaveIpdMedicationChartEntryRequestValidator());
    }
}

public sealed class CreateIpdProcedureRecordCommandValidator : AbstractValidator<CreateIpdProcedureRecordCommand>
{
    public CreateIpdProcedureRecordCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty(); RuleFor(x => x.ApplicationId).NotEmpty(); RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new SaveIpdProcedureRecordRequestValidator());
    }
}

public sealed class UpdateIpdProcedureRecordCommandValidator : AbstractValidator<UpdateIpdProcedureRecordCommand>
{
    public UpdateIpdProcedureRecordCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty(); RuleFor(x => x.NoteId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty(); RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new SaveIpdProcedureRecordRequestValidator());
    }
}

public sealed class CreateIpdLabResultSetCommandValidator : AbstractValidator<CreateIpdLabResultSetCommand>
{
    public CreateIpdLabResultSetCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty(); RuleFor(x => x.ApplicationId).NotEmpty(); RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new SaveIpdLabResultSetRequestValidator());
    }
}

public sealed class ReplaceIpdLabResultSetCommandValidator : AbstractValidator<ReplaceIpdLabResultSetCommand>
{
    public ReplaceIpdLabResultSetCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty(); RuleFor(x => x.ResultSetId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty(); RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new SaveIpdLabResultSetRequestValidator());
    }
}

public sealed class DeleteIpdLabResultSetCommandValidator : AbstractValidator<DeleteIpdLabResultSetCommand>
{
    public DeleteIpdLabResultSetCommandValidator()
    {
        RuleFor(x => x.IpdRegistrationId).NotEmpty(); RuleFor(x => x.ResultSetId).NotEmpty();
        RuleFor(x => x.ApplicationId).NotEmpty(); RuleFor(x => x.UserId).NotEmpty();
    }
}

public sealed class DeleteIpdPvExaminationCommandValidator : IpdEntryDeleteCommandValidatorBase<DeleteIpdPvExaminationCommand>;
public sealed class DeleteIpdMedicationChartEntryCommandValidator : IpdEntryDeleteCommandValidatorBase<DeleteIpdMedicationChartEntryCommand>;
public sealed class DeleteIpdProcedureRecordCommandValidator : IpdEntryDeleteCommandValidatorBase<DeleteIpdProcedureRecordCommand>;

public sealed class GetIpdPvExaminationsQueryValidator : IpdEntryListQueryValidatorBase<GetIpdPvExaminationsQuery>;
public sealed class GetIpdMedicationChartEntriesQueryValidator : IpdEntryListQueryValidatorBase<GetIpdMedicationChartEntriesQuery>;
public sealed class GetIpdProcedureRecordsQueryValidator : IpdEntryListQueryValidatorBase<GetIpdProcedureRecordsQuery>;
public sealed class GetIpdLabResultSetsQueryValidator : IpdEntryListQueryValidatorBase<GetIpdLabResultSetsQuery>;
