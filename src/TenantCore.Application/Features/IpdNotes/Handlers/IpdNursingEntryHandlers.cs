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

// ── Nurse notes ────────────────────────────────────────────────────────────────

public sealed class CreateIpdNursingNoteHandler(
    IIpdClinicalWriteGuard writeGuard, IIpdEntryRepository<IpdNursingNote> repository, IClinicStaffNameResolver staffNameResolver)
    : IRequestHandler<CreateIpdNursingNoteCommand, IpdNursingNoteDto>
{
    public async Task<IpdNursingNoteDto> Handle(CreateIpdNursingNoteCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(
            request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Note, cancellationToken);
        var recordedAt = IpdEntryRules.ValidRecordedAt(request.Request.RecordedAt, registration);
        var author = await staffNameResolver.GetDisplayNameAsync(request.ApplicationId, request.UserId, cancellationToken);

        var entry = IpdNursingNote.Create(request.ApplicationId, registration.Id, recordedAt, request.UserId, author,
            request.Request.SisterName, request.Request.Note);

        await repository.AddAsync(entry, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return IpdNoteTranslator.ToDto(entry);
    }
}

public sealed class UpdateIpdNursingNoteHandler(IIpdClinicalWriteGuard writeGuard, IIpdEntryRepository<IpdNursingNote> repository)
    : IRequestHandler<UpdateIpdNursingNoteCommand, IpdNursingNoteDto>
{
    public async Task<IpdNursingNoteDto> Handle(UpdateIpdNursingNoteCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(
            request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Note, cancellationToken);
        var entry = await repository.GetForRegistrationAsync(request.NoteId, registration.Id, request.ApplicationId, cancellationToken)
            ?? throw new NotFoundException(nameof(IpdNursingNote), request.NoteId);

        entry.Update(IpdEntryRules.ValidRecordedAt(request.Request.RecordedAt, registration), request.UserId,
            request.Request.SisterName, request.Request.Note);

        await repository.SaveChangesAsync(cancellationToken);
        return IpdNoteTranslator.ToDto(entry);
    }
}

public sealed class DeleteIpdNursingNoteHandler(IIpdClinicalWriteGuard writeGuard, IIpdEntryRepository<IpdNursingNote> repository)
    : IpdEntryDeleteHandlerBase<DeleteIpdNursingNoteCommand, IpdNursingNote>(writeGuard, repository);

public sealed class GetIpdNursingNotesHandler(IIpdEntryRepository<IpdNursingNote> repository, IIpdAdmissionReadGuard readGuard)
    : IpdEntryListHandlerBase<GetIpdNursingNotesQuery, IpdNursingNote, IpdNursingNoteDto>(repository, readGuard)
{
    protected override IpdNursingNoteDto Map(IpdNursingNote entry) => IpdNoteTranslator.ToDto(entry);
}

// ── Temperature chart ──────────────────────────────────────────────────────────

public sealed class CreateIpdTemperatureEntryHandler(
    IIpdClinicalWriteGuard writeGuard, IIpdEntryRepository<IpdTemperatureEntry> repository, IClinicStaffNameResolver staffNameResolver)
    : IRequestHandler<CreateIpdTemperatureEntryCommand, IpdTemperatureEntryDto>
{
    public async Task<IpdTemperatureEntryDto> Handle(CreateIpdTemperatureEntryCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(
            request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Note, cancellationToken);
        var recordedAt = IpdEntryRules.ValidRecordedAt(request.Request.RecordedAt, registration);
        var author = await staffNameResolver.GetDisplayNameAsync(request.ApplicationId, request.UserId, cancellationToken);

        var entry = IpdTemperatureEntry.Create(request.ApplicationId, registration.Id, recordedAt, request.UserId, author,
            request.Request.SisterName, request.Request.TemperatureF);

        await repository.AddAsync(entry, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return IpdNoteTranslator.ToDto(entry);
    }
}

public sealed class UpdateIpdTemperatureEntryHandler(IIpdClinicalWriteGuard writeGuard, IIpdEntryRepository<IpdTemperatureEntry> repository)
    : IRequestHandler<UpdateIpdTemperatureEntryCommand, IpdTemperatureEntryDto>
{
    public async Task<IpdTemperatureEntryDto> Handle(UpdateIpdTemperatureEntryCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(
            request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Note, cancellationToken);
        var entry = await repository.GetForRegistrationAsync(request.NoteId, registration.Id, request.ApplicationId, cancellationToken)
            ?? throw new NotFoundException(nameof(IpdTemperatureEntry), request.NoteId);

        entry.Update(IpdEntryRules.ValidRecordedAt(request.Request.RecordedAt, registration), request.UserId,
            request.Request.SisterName, request.Request.TemperatureF);

        await repository.SaveChangesAsync(cancellationToken);
        return IpdNoteTranslator.ToDto(entry);
    }
}

public sealed class DeleteIpdTemperatureEntryHandler(IIpdClinicalWriteGuard writeGuard, IIpdEntryRepository<IpdTemperatureEntry> repository)
    : IpdEntryDeleteHandlerBase<DeleteIpdTemperatureEntryCommand, IpdTemperatureEntry>(writeGuard, repository);

public sealed class GetIpdTemperatureEntriesHandler(IIpdEntryRepository<IpdTemperatureEntry> repository, IIpdAdmissionReadGuard readGuard)
    : IpdEntryListHandlerBase<GetIpdTemperatureEntriesQuery, IpdTemperatureEntry, IpdTemperatureEntryDto>(repository, readGuard)
{
    protected override IpdTemperatureEntryDto Map(IpdTemperatureEntry entry) => IpdNoteTranslator.ToDto(entry);
}

// ── Monitoring chart ───────────────────────────────────────────────────────────

public sealed class CreateIpdMonitoringEntryHandler(
    IIpdClinicalWriteGuard writeGuard, IIpdEntryRepository<IpdMonitoringEntry> repository, IClinicStaffNameResolver staffNameResolver)
    : IRequestHandler<CreateIpdMonitoringEntryCommand, IpdMonitoringEntryDto>
{
    public async Task<IpdMonitoringEntryDto> Handle(CreateIpdMonitoringEntryCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(
            request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Note, cancellationToken);
        var r = request.Request;
        var recordedAt = IpdEntryRules.ValidRecordedAt(r.RecordedAt, registration);
        var author = await staffNameResolver.GetDisplayNameAsync(request.ApplicationId, request.UserId, cancellationToken);

        var entry = IpdMonitoringEntry.Create(request.ApplicationId, registration.Id, recordedAt, request.UserId, author,
            r.SisterName, r.BpSystolic, r.BpDiastolic, r.PulsePerMin, r.Bleeding, r.UrineOutputMl, r.Spo2Percent, r.Other);

        await repository.AddAsync(entry, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return IpdNoteTranslator.ToDto(entry);
    }
}

public sealed class UpdateIpdMonitoringEntryHandler(IIpdClinicalWriteGuard writeGuard, IIpdEntryRepository<IpdMonitoringEntry> repository)
    : IRequestHandler<UpdateIpdMonitoringEntryCommand, IpdMonitoringEntryDto>
{
    public async Task<IpdMonitoringEntryDto> Handle(UpdateIpdMonitoringEntryCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(
            request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Note, cancellationToken);
        var entry = await repository.GetForRegistrationAsync(request.NoteId, registration.Id, request.ApplicationId, cancellationToken)
            ?? throw new NotFoundException(nameof(IpdMonitoringEntry), request.NoteId);
        var r = request.Request;

        entry.Update(IpdEntryRules.ValidRecordedAt(r.RecordedAt, registration), request.UserId,
            r.SisterName, r.BpSystolic, r.BpDiastolic, r.PulsePerMin, r.Bleeding, r.UrineOutputMl, r.Spo2Percent, r.Other);

        await repository.SaveChangesAsync(cancellationToken);
        return IpdNoteTranslator.ToDto(entry);
    }
}

public sealed class DeleteIpdMonitoringEntryHandler(IIpdClinicalWriteGuard writeGuard, IIpdEntryRepository<IpdMonitoringEntry> repository)
    : IpdEntryDeleteHandlerBase<DeleteIpdMonitoringEntryCommand, IpdMonitoringEntry>(writeGuard, repository);

public sealed class GetIpdMonitoringEntriesHandler(IIpdEntryRepository<IpdMonitoringEntry> repository, IIpdAdmissionReadGuard readGuard)
    : IpdEntryListHandlerBase<GetIpdMonitoringEntriesQuery, IpdMonitoringEntry, IpdMonitoringEntryDto>(repository, readGuard)
{
    protected override IpdMonitoringEntryDto Map(IpdMonitoringEntry entry) => IpdNoteTranslator.ToDto(entry);
}
