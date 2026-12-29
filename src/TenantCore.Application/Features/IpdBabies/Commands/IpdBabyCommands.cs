using MediatR;
using TenantCore.Application.Common;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Application.Features.IpdBabies.Commands;

// Baby records (spec §5) and the clinic birth certificate (spec §6, D7).
// Log context: identifiers only — never sex, weight, MCTS number or the void reason (ADR-011).

public sealed record CreateIpdBabyRecordCommand(
    Guid IpdRegistrationId, Guid ApplicationId, Guid UserId, CreateIpdBabyRecordRequest Request)
    : IRequest<IpdBabyRecordDto>, IBusinessAction, IActionLogContext
{
    public string ActionName => "IPD Baby Record Create";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}";
}

public sealed record UpdateIpdBabyRecordCommand(
    Guid IpdRegistrationId, Guid BabyId, Guid ApplicationId, Guid UserId, UpdateIpdBabyRecordRequest Request)
    : IRequest<IpdBabyRecordDto>, IBusinessAction, IActionLogContext
{
    public string ActionName => "IPD Baby Record Update";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; babyId={BabyId}";
}

public sealed record DeleteIpdBabyRecordCommand(Guid IpdRegistrationId, Guid BabyId, Guid ApplicationId, Guid UserId)
    : IRequest, IBusinessAction, IActionLogContext
{
    public string ActionName => "IPD Baby Record Delete";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; babyId={BabyId}";
}

// Idempotent: issues the number on the first call, returns the same certificate afterwards.
public sealed record IssueBirthCertificateCommand(Guid IpdRegistrationId, Guid BabyId, Guid ApplicationId, Guid UserId)
    : IRequest<BirthCertificateDto>, IBusinessAction, IActionLogContext
{
    public string ActionName => "Birth Certificate Issue";
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; babyId={BabyId}";
}

public sealed record VoidBirthCertificateCommand(Guid IpdRegistrationId, Guid BabyId, Guid ApplicationId, Guid UserId, string Reason)
    : IRequest, IBusinessAction, IActionLogContext
{
    public string ActionName => "Birth Certificate Void";
    // The reason is free text and may name the patient — never logged.
    public string? ActionLogContext => $"ipdRegistrationId={IpdRegistrationId}; babyId={BabyId}";
}
