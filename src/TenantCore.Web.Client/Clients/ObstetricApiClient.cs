using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using TenantCore.Shared.Dtos;
using TenantCore.Shared.Dtos.Auth;
using TenantCore.Web.Client.Services;

namespace TenantCore.Web.Client.Clients;

public class ObstetricApiClient(HttpClient httpClient, AuthStateService authState) : IObstetricApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private void SetAuth() =>
        httpClient.DefaultRequestHeaders.Authorization = string.IsNullOrEmpty(authState.AccessToken)
            ? null
            : new AuthenticationHeaderValue("Bearer", authState.AccessToken);

    private static Task<ApiResponse<T>> Ok<T>(HttpResponseMessage response)
        => ApiResponseReader.ReadAsync<T>(response);

    private static ApiResponse<T> Fail<T>(string message) =>
        new() { Success = false, Message = message, Errors = [message] };

    public async Task<ApiResponse<ObstetricDatesDto>> GetObstetricDatesAsync(Guid prescriptionId)
    {
        try
        {
            SetAuth();
            var response = await httpClient.GetAsync($"api/obstetric/prescriptions/{prescriptionId}/dates");
            return await Ok<ObstetricDatesDto>(response);
        }
        catch (Exception ex) { return Fail<ObstetricDatesDto>(ex.Message); }
    }

    public async Task<ApiResponse<UsgChartDto>> GetUsgChartAsync(Guid patientId)
    {
        try
        {
            SetAuth();
            var response = await httpClient.GetAsync($"api/obstetric/patients/{patientId}/usg-chart");
            return await Ok<UsgChartDto>(response);
        }
        catch (Exception ex) { return Fail<UsgChartDto>(ex.Message); }
    }

    public async Task<ApiResponse<ObstetricDatesDto>> SetLmpAsync(Guid prescriptionId, SetLmpRequest request)
    {
        try
        {
            SetAuth();
            var response = await httpClient.PutAsJsonAsync($"api/obstetric/prescriptions/{prescriptionId}/lmp", request, JsonOptions);
            return await Ok<ObstetricDatesDto>(response);
        }
        catch (Exception ex) { return Fail<ObstetricDatesDto>(ex.Message); }
    }

    public async Task<ApiResponse<ObstetricDatesDto>> ClearLmpAsync(Guid prescriptionId)
    {
        try
        {
            SetAuth();
            var response = await httpClient.DeleteAsync($"api/obstetric/prescriptions/{prescriptionId}/lmp");
            return await Ok<ObstetricDatesDto>(response);
        }
        catch (Exception ex) { return Fail<ObstetricDatesDto>(ex.Message); }
    }

    public async Task<ApiResponse<ObstetricDatesDto>> SetEddByUsgAsync(Guid prescriptionId, SetEddByUsgRequest request)
    {
        try
        {
            SetAuth();
            var response = await httpClient.PutAsJsonAsync($"api/obstetric/prescriptions/{prescriptionId}/edd-by-usg", request, JsonOptions);
            return await Ok<ObstetricDatesDto>(response);
        }
        catch (Exception ex) { return Fail<ObstetricDatesDto>(ex.Message); }
    }

    public async Task<ApiResponse<IEnumerable<HistoryLookupItemDto>>> GetHistoryLookupItemsAsync()
    {
        try
        {
            SetAuth();
            var response = await httpClient.GetAsync("api/obstetric/history-lookup");
            return await Ok<IEnumerable<HistoryLookupItemDto>>(response);
        }
        catch (Exception ex) { return Fail<IEnumerable<HistoryLookupItemDto>>(ex.Message); }
    }

    public async Task<ApiResponse<HistoryLookupItemDto>> AddHistoryLookupItemAsync(AddHistoryLookupItemDto dto)
    {
        try
        {
            SetAuth();
            var response = await httpClient.PostAsJsonAsync("api/obstetric/history-lookup", dto, JsonOptions);
            return await Ok<HistoryLookupItemDto>(response);
        }
        catch (Exception ex) { return Fail<HistoryLookupItemDto>(ex.Message); }
    }

    // ipd-clinical-flow D8: Clinic Admin only; the server returns 404 for global defaults.
    public async Task<ApiResponse> DeleteHistoryLookupItemAsync(Guid id)
    {
        try
        {
            SetAuth();
            return await ApiResponseReader.ReadAsync(await httpClient.DeleteAsync($"api/obstetric/history-lookup/{id}"));
        }
        catch (Exception ex) { return new ApiResponse { Success = false, Message = ex.Message }; }
    }
}
