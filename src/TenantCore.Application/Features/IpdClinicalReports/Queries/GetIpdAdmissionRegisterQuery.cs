using MediatR;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Application.Features.IpdClinicalReports.Queries;

// Modes: CurrentlyAdmitted = true (dates ignored) · a date range · or PatientId alone
// (that patient's full IPD history, spec §7 "Patient IPD history").
public sealed record GetIpdAdmissionRegisterQuery(
    Guid ApplicationId,
    DateTime? FromUtc,
    DateTime? ToUtc,
    bool CurrentlyAdmitted,
    Guid? PatientId) : IRequest<IReadOnlyList<IpdAdmissionRegisterRowDto>>;
