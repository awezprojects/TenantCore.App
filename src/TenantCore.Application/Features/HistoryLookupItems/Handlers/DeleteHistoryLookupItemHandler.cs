using MediatR;
using TenantCore.Application.Common;
using TenantCore.Application.Features.HistoryLookupItems.Commands;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Exceptions;
using TenantCore.Domain.Interfaces;

namespace TenantCore.Application.Features.HistoryLookupItems.Handlers;

public sealed class DeleteHistoryLookupItemHandler(
    IHistoryLookupItemRepository repository,
    IApplicationAccessValidator accessValidator)
    : IRequestHandler<DeleteHistoryLookupItemCommand>
{
    public async Task Handle(DeleteHistoryLookupItemCommand request, CancellationToken cancellationToken)
    {
        if (!accessValidator.CanAccess(request.ApplicationId))
            throw new UnauthorizedAccessException("Access denied.");

        // Global defaults (ApplicationId == null) and other clinics' rows are never returned
        // here, so both surface as 404 — a clinic cannot delete what it does not own.
        var item = await repository.GetClinicOwnedAsync(request.Id, request.ApplicationId, cancellationToken)
            ?? throw new NotFoundException(nameof(HistoryLookupItem), request.Id);

        repository.Delete(item);
        await repository.SaveChangesAsync(cancellationToken);
    }
}
