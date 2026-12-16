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

public sealed class CreateIpdClinicalNoteHandler(
    IIpdClinicalWriteGuard writeGuard,
    IIpdEntryRepository<IpdClinicalNote> repository,
    IClinicStaffNameResolver staffNameResolver)
    : IRequestHandler<CreateIpdClinicalNoteCommand, IpdClinicalNoteDto>
{
    public async Task<IpdClinicalNoteDto> Handle(CreateIpdClinicalNoteCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(
            request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Note, cancellationToken);
        var r = request.Request;
        var recordedAt = IpdEntryRules.ValidRecordedAt(r.RecordedAt, registration);
        var author = await staffNameResolver.GetDisplayNameAsync(request.ApplicationId, request.UserId, cancellationToken);

        var note = IpdClinicalNote.Create(
            request.ApplicationId, registration.Id, recordedAt, request.UserId, author,
            r.SeenByDoctorName, r.GeneralCondition, r.TemperatureF, r.PulsePerMin, r.BpSystolic, r.BpDiastolic,
            r.Spo2Percent, r.Cvs, r.Rs, IpdNoteTranslator.ToItems(r.Items));

        await repository.AddAsync(note, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return IpdNoteTranslator.ToDto(note);
    }
}

public sealed class UpdateIpdClinicalNoteHandler(
    IIpdClinicalWriteGuard writeGuard,
    IIpdEntryRepository<IpdClinicalNote> repository)
    : IRequestHandler<UpdateIpdClinicalNoteCommand, IpdClinicalNoteDto>
{
    public async Task<IpdClinicalNoteDto> Handle(UpdateIpdClinicalNoteCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(
            request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Note, cancellationToken);
        var note = await repository.GetForRegistrationAsync(request.NoteId, registration.Id, request.ApplicationId, cancellationToken)
            ?? throw new NotFoundException(nameof(IpdClinicalNote), request.NoteId);
        var r = request.Request;

        // Tracked entity: change tracking persists the edit and the replaced list items — no Update().
        note.Update(
            IpdEntryRules.ValidRecordedAt(r.RecordedAt, registration), request.UserId,
            r.SeenByDoctorName, r.GeneralCondition, r.TemperatureF, r.PulsePerMin, r.BpSystolic, r.BpDiastolic,
            r.Spo2Percent, r.Cvs, r.Rs, IpdNoteTranslator.ToItems(r.Items));

        await repository.SaveChangesAsync(cancellationToken);
        return IpdNoteTranslator.ToDto(note);
    }
}

public sealed class DeleteIpdClinicalNoteHandler(IIpdClinicalWriteGuard writeGuard, IIpdEntryRepository<IpdClinicalNote> repository)
    : IpdEntryDeleteHandlerBase<DeleteIpdClinicalNoteCommand, IpdClinicalNote>(writeGuard, repository);

public sealed class GetIpdClinicalNotesHandler(IIpdEntryRepository<IpdClinicalNote> repository, IIpdAdmissionReadGuard readGuard)
    : IpdEntryListHandlerBase<GetIpdClinicalNotesQuery, IpdClinicalNote, IpdClinicalNoteDto>(repository, readGuard)
{
    protected override IpdClinicalNoteDto Map(IpdClinicalNote entry) => IpdNoteTranslator.ToDto(entry);
}
