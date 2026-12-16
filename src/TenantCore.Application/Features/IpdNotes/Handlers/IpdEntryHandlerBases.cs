using MediatR;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdClinicalRecords.Services;
using TenantCore.Application.Features.IpdNotes.Common;
using TenantCore.Domain.Common;
using TenantCore.Domain.Exceptions;
using TenantCore.Domain.Interfaces;

namespace TenantCore.Application.Features.IpdNotes.Handlers;

/// <summary>
/// ipd-clinical-flow D2: list behaviour shared by every repeatable entry type — tenant-filtered,
/// admission-filtered, deleted rows excluded. Concrete sealed handlers only supply the mapping.
/// </summary>
public abstract class IpdEntryListHandlerBase<TQuery, TEntry, TDto>(
    IIpdEntryRepository<TEntry> repository,
    IIpdAdmissionReadGuard readGuard)
    : IRequestHandler<TQuery, IReadOnlyList<TDto>>
    where TQuery : IRequest<IReadOnlyList<TDto>>, IIpdEntryListQuery
    where TEntry : IpdEntryBase
{
    protected abstract TDto Map(TEntry entry);

    public async Task<IReadOnlyList<TDto>> Handle(TQuery request, CancellationToken cancellationToken)
    {
        // DEF-IPDC-09: unknown or other-clinic admission → 404, not 200 with an empty list.
        await readGuard.EnsureVisibleAsync(request.IpdRegistrationId, request.ApplicationId, cancellationToken);

        var entries = await repository.ListForRegistrationAsync(
            request.IpdRegistrationId, request.ApplicationId, request.FromUtc, request.ToUtc, cancellationToken);
        return entries.Select(Map).ToList();
    }
}

/// <summary>
/// ipd-clinical-flow D6: soft delete shared by every repeatable entry type — edit-window guard,
/// then the entry must belong to this admission AND clinic, then it is marked deleted (kept).
/// </summary>
public abstract class IpdEntryDeleteHandlerBase<TCommand, TEntry>(
    IIpdClinicalWriteGuard writeGuard,
    IIpdEntryRepository<TEntry> repository)
    : IRequestHandler<TCommand>
    where TCommand : IRequest, IIpdEntryDeleteCommand
    where TEntry : IpdEntryBase
{
    public async Task Handle(TCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(
            request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Note, cancellationToken);

        var entry = await repository.GetForRegistrationAsync(request.NoteId, registration.Id, request.ApplicationId, cancellationToken)
            ?? throw new NotFoundException(typeof(TEntry).Name, request.NoteId);

        entry.MarkDeleted(request.UserId);
        await repository.SaveChangesAsync(cancellationToken);
    }
}
