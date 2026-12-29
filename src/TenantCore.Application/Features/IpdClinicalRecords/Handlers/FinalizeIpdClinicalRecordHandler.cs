using MediatR;
using TenantCore.Application.Features.IpdClinicalRecords.Commands;
using TenantCore.Application.Features.IpdClinicalRecords.Services;
using TenantCore.Application.Features.IpdClinicalRecords.Translators;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Exceptions;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Application.Features.IpdClinicalRecords.Handlers;

public sealed class FinalizeIpdClinicalRecordHandler(
    IIpdClinicalWriteGuard writeGuard,
    IIpdClinicalRecordRepository clinicalRecordRepository,
    IClinicStaffNameResolver staffNameResolver)
    : IRequestHandler<FinalizeIpdClinicalRecordCommand, IpdClinicalRecordDto>
{
    public async Task<IpdClinicalRecordDto> Handle(FinalizeIpdClinicalRecordCommand request, CancellationToken cancellationToken)
    {
        var registration = await writeGuard.EnsureWritableAsync(
            request.IpdRegistrationId, request.ApplicationId, IpdClinicalWriteKind.Record, cancellationToken);

        var record = await clinicalRecordRepository.GetByRegistrationAsync(
                registration.Id, request.ApplicationId, tracking: true, cancellationToken)
            ?? throw new NotFoundException(nameof(IpdClinicalRecord), registration.Id);

        clinicalRecordRepository.SetExpectedRowVersion(record, Convert.FromBase64String(request.RowVersion));

        var userName = await staffNameResolver.GetDisplayNameAsync(request.ApplicationId, request.UserId, cancellationToken);

        // Throws InvalidOperationException (409) unless discharged + at least one diagnosis.
        record.Finalize(registration.Status, request.UserId, userName);
        record.SetUpdatedBy(request.UserId.ToString());

        await clinicalRecordRepository.SaveChangesAsync(cancellationToken);
        return IpdClinicalRecordTranslator.ToDto(record);
    }
}
