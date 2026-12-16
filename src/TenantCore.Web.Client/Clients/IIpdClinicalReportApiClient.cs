using TenantCore.Shared.Dtos.Auth;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Web.Client.Clients;

/// <summary>
/// ipd-clinical-flow D5: clinical registers (api/ipd-clinical-reports — not billing-gated).
/// Each call returns the complete set; pages cache it and slice it in memory (rule 7).
/// </summary>
public interface IIpdClinicalReportApiClient
{
    Task<ApiResponse<IReadOnlyList<IpdAdmissionRegisterRowDto>>> GetAdmissionRegisterAsync(
        DateTime? fromUtc, DateTime? toUtc, bool currentlyAdmitted, Guid? patientId);

    Task<ApiResponse<IReadOnlyList<IpdDeliveryRegisterRowDto>>> GetDeliveryRegisterAsync(DateTime fromUtc, DateTime toUtc);
}
