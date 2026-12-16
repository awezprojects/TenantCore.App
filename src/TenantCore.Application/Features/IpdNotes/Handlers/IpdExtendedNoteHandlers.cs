using MediatR;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdClinicalRecords.Services;
using TenantCore.Application.Features.IpdNotes.Commands;
using TenantCore.Application.Features.IpdNotes.Queries;
using TenantCore.Application.Features.IpdNotes.Services;
using TenantCore.Application.Features.IpdNotes.Translators;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Exceptions;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Application.Features.IpdNotes.Handlers;

// ── PV examination ─────────────────────────────────────────────────────────────

public sealed class CreateIpdPvExaminationHandler(
    IIpdClinicalWriteGuard writeGuard, IIpdEntryRepository<IpdPvExamination> repository, IClinicStaffNameResolver staffNameResolver)
    : IRequestHandler<CreateIpdPvExaminationCommand, IpdPvExaminationDto>
{
    public async Task<IpdPvExaminationDto> Handle(CreateIpdPvExaminationCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Note, cancellationToken);
        var r = request.Request;
        var recordedAt = IpdEntryRules.ValidRecordedAt(r.RecordedAt, registration);
        var author = await staffNameResolver.GetDisplayNameAsync(request.ApplicationId, request.UserId, cancellationToken);

        var entry = IpdPvExamination.Create(request.ApplicationId, registration.Id, recordedAt, request.UserId, author,
            r.DoneByName, r.CervicalOs, r.Effacement, r.Station, r.Presentation, r.Membranes, r.Pelvis, r.Caput, r.Moulding, r.Others);
        await repository.AddAsync(entry, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return IpdExtendedNoteTranslator.ToDto(entry);
    }
}

public sealed class UpdateIpdPvExaminationHandler(IIpdClinicalWriteGuard writeGuard, IIpdEntryRepository<IpdPvExamination> repository)
    : IRequestHandler<UpdateIpdPvExaminationCommand, IpdPvExaminationDto>
{
    public async Task<IpdPvExaminationDto> Handle(UpdateIpdPvExaminationCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Note, cancellationToken);
        var entry = await repository.GetForRegistrationAsync(request.NoteId, registration.Id, request.ApplicationId, cancellationToken)
            ?? throw new NotFoundException(nameof(IpdPvExamination), request.NoteId);
        var r = request.Request;

        entry.Update(IpdEntryRules.ValidRecordedAt(r.RecordedAt, registration), request.UserId,
            r.DoneByName, r.CervicalOs, r.Effacement, r.Station, r.Presentation, r.Membranes, r.Pelvis, r.Caput, r.Moulding, r.Others);
        await repository.SaveChangesAsync(cancellationToken);
        return IpdExtendedNoteTranslator.ToDto(entry);
    }
}

public sealed class DeleteIpdPvExaminationHandler(IIpdClinicalWriteGuard writeGuard, IIpdEntryRepository<IpdPvExamination> repository)
    : IpdEntryDeleteHandlerBase<DeleteIpdPvExaminationCommand, IpdPvExamination>(writeGuard, repository);

public sealed class GetIpdPvExaminationsHandler(IIpdEntryRepository<IpdPvExamination> repository, IIpdAdmissionReadGuard readGuard)
    : IpdEntryListHandlerBase<GetIpdPvExaminationsQuery, IpdPvExamination, IpdPvExaminationDto>(repository, readGuard)
{
    protected override IpdPvExaminationDto Map(IpdPvExamination entry) => IpdExtendedNoteTranslator.ToDto(entry);
}

// ── Drug chart ─────────────────────────────────────────────────────────────────

/// <summary>
/// Spec §12 note: the drug chart picks from the Medicine master first. A picked medicine must be a
/// system medicine or this clinic's own, and its master name is what is stored (snapshot).
/// </summary>
internal static class MedicationRules
{
    public static async Task<string> ResolveDrugNameAsync(
        IMedicineRepository medicines, Guid? medicineId, string typedName, Guid applicationId, CancellationToken ct)
    {
        if (medicineId is not { } id) return typedName.Trim();

        var medicine = await medicines.GetByIdAsync(id, ct);
        if (medicine is null || (medicine.ApplicationId is not null && medicine.ApplicationId != applicationId))
            throw new DomainValidationException("The selected medicine was not found.");

        return medicine.Name;
    }
}

public sealed class CreateIpdMedicationChartEntryHandler(
    IIpdClinicalWriteGuard writeGuard, IIpdEntryRepository<IpdMedicationChartEntry> repository,
    IMedicineRepository medicineRepository, IClinicStaffNameResolver staffNameResolver)
    : IRequestHandler<CreateIpdMedicationChartEntryCommand, IpdMedicationChartEntryDto>
{
    public async Task<IpdMedicationChartEntryDto> Handle(CreateIpdMedicationChartEntryCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Note, cancellationToken);
        var r = request.Request;
        var recordedAt = IpdEntryRules.ValidRecordedAt(r.RecordedAt, registration);
        var drugName = await MedicationRules.ResolveDrugNameAsync(medicineRepository, r.MedicineId, r.DrugName, request.ApplicationId, cancellationToken);
        var author = await staffNameResolver.GetDisplayNameAsync(request.ApplicationId, request.UserId, cancellationToken);

        var entry = IpdMedicationChartEntry.Create(request.ApplicationId, registration.Id, recordedAt, request.UserId, author,
            r.MedicineId, drugName, r.Dose, r.Route, r.SisterName);
        await repository.AddAsync(entry, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return IpdExtendedNoteTranslator.ToDto(entry);
    }
}

public sealed class UpdateIpdMedicationChartEntryHandler(
    IIpdClinicalWriteGuard writeGuard, IIpdEntryRepository<IpdMedicationChartEntry> repository, IMedicineRepository medicineRepository)
    : IRequestHandler<UpdateIpdMedicationChartEntryCommand, IpdMedicationChartEntryDto>
{
    public async Task<IpdMedicationChartEntryDto> Handle(UpdateIpdMedicationChartEntryCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Note, cancellationToken);
        var entry = await repository.GetForRegistrationAsync(request.NoteId, registration.Id, request.ApplicationId, cancellationToken)
            ?? throw new NotFoundException(nameof(IpdMedicationChartEntry), request.NoteId);
        var r = request.Request;
        var drugName = await MedicationRules.ResolveDrugNameAsync(medicineRepository, r.MedicineId, r.DrugName, request.ApplicationId, cancellationToken);

        entry.Update(IpdEntryRules.ValidRecordedAt(r.RecordedAt, registration), request.UserId, r.MedicineId, drugName, r.Dose, r.Route, r.SisterName);
        await repository.SaveChangesAsync(cancellationToken);
        return IpdExtendedNoteTranslator.ToDto(entry);
    }
}

public sealed class DeleteIpdMedicationChartEntryHandler(IIpdClinicalWriteGuard writeGuard, IIpdEntryRepository<IpdMedicationChartEntry> repository)
    : IpdEntryDeleteHandlerBase<DeleteIpdMedicationChartEntryCommand, IpdMedicationChartEntry>(writeGuard, repository);

public sealed class GetIpdMedicationChartEntriesHandler(IIpdEntryRepository<IpdMedicationChartEntry> repository, IIpdAdmissionReadGuard readGuard)
    : IpdEntryListHandlerBase<GetIpdMedicationChartEntriesQuery, IpdMedicationChartEntry, IpdMedicationChartEntryDto>(repository, readGuard)
{
    protected override IpdMedicationChartEntryDto Map(IpdMedicationChartEntry entry) => IpdExtendedNoteTranslator.ToDto(entry);
}

// ── Procedure record ───────────────────────────────────────────────────────────

public sealed class CreateIpdProcedureRecordHandler(
    IIpdClinicalWriteGuard writeGuard, IIpdEntryRepository<IpdProcedureRecord> repository, IClinicStaffNameResolver staffNameResolver)
    : IRequestHandler<CreateIpdProcedureRecordCommand, IpdProcedureRecordDto>
{
    public async Task<IpdProcedureRecordDto> Handle(CreateIpdProcedureRecordCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Note, cancellationToken);
        var recordedAt = IpdEntryRules.ValidRecordedAt(request.Request.RecordedAt, registration);
        var author = await staffNameResolver.GetDisplayNameAsync(request.ApplicationId, request.UserId, cancellationToken);

        var entry = IpdProcedureRecord.Create(request.ApplicationId, registration.Id, recordedAt, request.UserId, author,
            request.Request.Notes, IpdNoteTranslator.ToItems(request.Request.Items));
        await repository.AddAsync(entry, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return IpdExtendedNoteTranslator.ToDto(entry);
    }
}

public sealed class UpdateIpdProcedureRecordHandler(IIpdClinicalWriteGuard writeGuard, IIpdEntryRepository<IpdProcedureRecord> repository)
    : IRequestHandler<UpdateIpdProcedureRecordCommand, IpdProcedureRecordDto>
{
    public async Task<IpdProcedureRecordDto> Handle(UpdateIpdProcedureRecordCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Note, cancellationToken);
        var entry = await repository.GetForRegistrationAsync(request.NoteId, registration.Id, request.ApplicationId, cancellationToken)
            ?? throw new NotFoundException(nameof(IpdProcedureRecord), request.NoteId);

        // Tracked: the replaced list items are persisted by change tracking — no Update().
        entry.Update(IpdEntryRules.ValidRecordedAt(request.Request.RecordedAt, registration), request.UserId,
            request.Request.Notes, IpdNoteTranslator.ToItems(request.Request.Items));
        await repository.SaveChangesAsync(cancellationToken);
        return IpdExtendedNoteTranslator.ToDto(entry);
    }
}

public sealed class DeleteIpdProcedureRecordHandler(IIpdClinicalWriteGuard writeGuard, IIpdEntryRepository<IpdProcedureRecord> repository)
    : IpdEntryDeleteHandlerBase<DeleteIpdProcedureRecordCommand, IpdProcedureRecord>(writeGuard, repository);

public sealed class GetIpdProcedureRecordsHandler(IIpdEntryRepository<IpdProcedureRecord> repository, IIpdAdmissionReadGuard readGuard)
    : IpdEntryListHandlerBase<GetIpdProcedureRecordsQuery, IpdProcedureRecord, IpdProcedureRecordDto>(repository, readGuard)
{
    protected override IpdProcedureRecordDto Map(IpdProcedureRecord entry) => IpdExtendedNoteTranslator.ToDto(entry);
}

// ── Lab result sets ────────────────────────────────────────────────────────────

internal static class LabSetBuilder
{
    public static List<IpdLabResult> Build(
        Guid applicationId, Guid ipdRegistrationId, DateTime recordedAtUtc, Guid userId, string author,
        Guid resultSetId, IEnumerable<SaveIpdLabResultValue> values) =>
        values
            .Where(v => !string.IsNullOrWhiteSpace(v.Value))
            .Select(v => IpdLabResult.Create(applicationId, ipdRegistrationId, recordedAtUtc, userId, author, resultSetId,
                v.TestCode, v.TestName, v.Value, LabTestCatalogue.Get(v.TestCode).Unit))
            .ToList();
}

public sealed class CreateIpdLabResultSetHandler(
    IIpdClinicalWriteGuard writeGuard, IIpdLabResultRepository repository, IClinicStaffNameResolver staffNameResolver)
    : IRequestHandler<CreateIpdLabResultSetCommand, IpdLabResultSetDto>
{
    public async Task<IpdLabResultSetDto> Handle(CreateIpdLabResultSetCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Note, cancellationToken);
        var recordedAt = IpdEntryRules.ValidRecordedAt(request.Request.RecordedAt, registration);
        var author = await staffNameResolver.GetDisplayNameAsync(request.ApplicationId, request.UserId, cancellationToken);

        var rows = LabSetBuilder.Build(request.ApplicationId, registration.Id, recordedAt, request.UserId, author, Guid.NewGuid(), request.Request.Values);
        foreach (var row in rows) await repository.AddAsync(row, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return IpdExtendedNoteTranslator.ToSetDtos(rows).Single();
    }
}

public sealed class ReplaceIpdLabResultSetHandler(
    IIpdClinicalWriteGuard writeGuard, IIpdLabResultRepository repository, IClinicStaffNameResolver staffNameResolver)
    : IRequestHandler<ReplaceIpdLabResultSetCommand, IpdLabResultSetDto>
{
    public async Task<IpdLabResultSetDto> Handle(ReplaceIpdLabResultSetCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Note, cancellationToken);
        var existing = await repository.GetSetForRegistrationAsync(request.ResultSetId, registration.Id, request.ApplicationId, cancellationToken);
        if (existing.Count == 0)
            throw new NotFoundException(nameof(IpdLabResult), request.ResultSetId);

        var recordedAt = IpdEntryRules.ValidRecordedAt(request.Request.RecordedAt, registration);
        var author = await staffNameResolver.GetDisplayNameAsync(request.ApplicationId, request.UserId, cancellationToken);

        // Old values are kept (soft-deleted) for the audit trail; the set keeps its id.
        foreach (var old in existing) old.MarkDeleted(request.UserId);
        var rows = LabSetBuilder.Build(request.ApplicationId, registration.Id, recordedAt, request.UserId, author, request.ResultSetId, request.Request.Values);
        foreach (var row in rows) await repository.AddAsync(row, cancellationToken);

        await repository.SaveChangesAsync(cancellationToken);
        return IpdExtendedNoteTranslator.ToSetDtos(rows).Single();
    }
}

public sealed class DeleteIpdLabResultSetHandler(IIpdClinicalWriteGuard writeGuard, IIpdLabResultRepository repository)
    : IRequestHandler<DeleteIpdLabResultSetCommand>
{
    public async Task Handle(DeleteIpdLabResultSetCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Note, cancellationToken);
        var existing = await repository.GetSetForRegistrationAsync(request.ResultSetId, registration.Id, request.ApplicationId, cancellationToken);
        if (existing.Count == 0)
            throw new NotFoundException(nameof(IpdLabResult), request.ResultSetId);

        foreach (var row in existing) row.MarkDeleted(request.UserId);
        await repository.SaveChangesAsync(cancellationToken);
    }
}

public sealed class GetIpdLabResultSetsHandler(IIpdLabResultRepository repository, IIpdAdmissionReadGuard readGuard)
    : IRequestHandler<GetIpdLabResultSetsQuery, IReadOnlyList<IpdLabResultSetDto>>
{
    public async Task<IReadOnlyList<IpdLabResultSetDto>> Handle(GetIpdLabResultSetsQuery request, CancellationToken cancellationToken)
    {
        // DEF-IPDC-09: unknown or other-clinic admission → 404, not 200 with an empty list.
        await readGuard.EnsureVisibleAsync(request.IpdRegistrationId, request.ApplicationId, cancellationToken);

        var rows = await repository.ListForRegistrationAsync(request.IpdRegistrationId, request.ApplicationId, request.FromUtc, request.ToUtc, cancellationToken);
        return IpdExtendedNoteTranslator.ToSetDtos(rows);
    }
}
