using MediatR;
using TenantCore.Application.Common;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Application.Features.IpdClinicalRecords.Commands;

// Upsert: the first save creates the record, later saves replace it (with a RowVersion check).
public sealed record SaveIpdClinicalRecordCommand(
    Guid IpdRegistrationId,
    Guid ApplicationId,
    Guid UserId,
    SaveIpdClinicalRecordRequest Request) : IRequest<IpdClinicalRecordDto>, IBusinessAction, IActionLogContext
{
    public string ActionName => "IPD Clinical Record Save";

    // Identifiers and counts only — never clinical values (ADR-011).
    public string? ActionLogContext =>
        $"ipdRegistrationId={IpdRegistrationId}; itemCount={Request.Items?.Count ?? 0}";
}
