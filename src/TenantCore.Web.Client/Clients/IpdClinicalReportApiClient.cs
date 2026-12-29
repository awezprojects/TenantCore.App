using System.Globalization;
using System.Net.Http.Headers;
using TenantCore.Shared.Dtos.Auth;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Web.Client.Services;

namespace TenantCore.Web.Client.Clients;

public class IpdClinicalReportApiClient(HttpClient httpClient, AuthStateService authState) : IIpdClinicalReportApiClient
{
    private void SetAuth() =>
        httpClient.DefaultRequestHeaders.Authorization = string.IsNullOrEmpty(authState.AccessToken)
            ? null
            : new AuthenticationHeaderValue("Bearer", authState.AccessToken);

    private static string Iso(DateTime utc) =>
        Uri.EscapeDataString(DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToString("O", CultureInfo.InvariantCulture));

    public async Task<ApiResponse<IReadOnlyList<IpdAdmissionRegisterRowDto>>> GetAdmissionRegisterAsync(
        DateTime? fromUtc, DateTime? toUtc, bool currentlyAdmitted, Guid? patientId)
    {
        try
        {
            SetAuth();
            var query = new List<string> { $"currentlyAdmitted={(currentlyAdmitted ? "true" : "false")}" };
            if (fromUtc is not null) query.Add($"fromUtc={Iso(fromUtc.Value)}");
            if (toUtc is not null) query.Add($"toUtc={Iso(toUtc.Value)}");
            if (patientId is not null) query.Add($"patientId={patientId}");

            var response = await httpClient.GetAsync($"api/ipd-clinical-reports/admissions?{string.Join('&', query)}");
            return await ApiResponseReader.ReadAsync<IReadOnlyList<IpdAdmissionRegisterRowDto>>(response);
        }
        catch (Exception ex)
        {
            return new ApiResponse<IReadOnlyList<IpdAdmissionRegisterRowDto>> { Success = false, Message = ex.Message };
        }
    }

    public async Task<ApiResponse<IReadOnlyList<IpdDeliveryRegisterRowDto>>> GetDeliveryRegisterAsync(DateTime fromUtc, DateTime toUtc)
    {
        try
        {
            SetAuth();
            var response = await httpClient.GetAsync($"api/ipd-clinical-reports/deliveries?fromUtc={Iso(fromUtc)}&toUtc={Iso(toUtc)}");
            return await ApiResponseReader.ReadAsync<IReadOnlyList<IpdDeliveryRegisterRowDto>>(response);
        }
        catch (Exception ex)
        {
            return new ApiResponse<IReadOnlyList<IpdDeliveryRegisterRowDto>> { Success = false, Message = ex.Message };
        }
    }
}
