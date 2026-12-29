using MediatR;
using TenantCore.Application.Features.IpdClinicalRecords.Commands;
using TenantCore.Application.Features.IpdClinicalRecords.Services;
using TenantCore.Application.Features.IpdClinicalRecords.Translators;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Exceptions;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Application.Features.IpdClinicalRecords.Handlers;

public sealed class AddIpdClinicalRecordAddendumHandler(
    IIpdClinicalWriteGuard writeGuard,
    IIpdClinicalRecordRepository clinicalRecordRepository,
    IClinicStaffNameResolver staffNameResolver)
    : IRequestHandler<AddIpdClinicalRecordAddendumCommand, IpdClinicalRecordAddendumDto>
{
    public async Task<IpdClinicalRecordAddendumDto> Handle(AddIpdClinicalRecordAddendumCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(
            request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Record, cancellationToken);

        var record = await clinicalRecordRepository.GetByRegistrationAsync(
                registration.Id, request.ApplicationId, tracking: true, cancellationToken)
            ?? throw new NotFoundException(nameof(IpdClinicalRecord), registration.Id);

        var userName = await staffNameResolver.GetDisplayNameAsync(request.ApplicationId, request.UserId, cancellationToken);

        // Throws InvalidOperationException (409) while the record is still a draft.
        var addendum = record.AddAddendum(request.Text, request.UserId, userName);

        await clinicalRecordRepository.SaveChangesAsync(cancellationToken);
        return IpdClinicalRecordTranslator.ToAddendumDto(addendum);
    }
}
