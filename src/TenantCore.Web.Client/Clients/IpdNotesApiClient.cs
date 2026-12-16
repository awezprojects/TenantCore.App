using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using TenantCore.Shared.Dtos.Auth;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Web.Client.Services;

namespace TenantCore.Web.Client.Clients;

public class IpdNotesApiClient(HttpClient httpClient, AuthStateService authState) : IIpdNotesApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private void SetAuth() =>
        httpClient.DefaultRequestHeaders.Authorization = string.IsNullOrEmpty(authState.AccessToken)
            ? null
            : new AuthenticationHeaderValue("Bearer", authState.AccessToken);

    private static string Url(Guid ipdRegistrationId, string type, Guid? noteId = null) =>
        $"api/ipd-registrations/{ipdRegistrationId}/notes/{type}" + (noteId is null ? string.Empty : $"/{noteId}");

    private async Task<ApiResponse<T>> GetAsync<T>(string url)
    {
        try { SetAuth(); return await ApiResponseReader.ReadAsync<T>(await httpClient.GetAsync(url)); }
        catch (Exception ex) { return new ApiResponse<T> { Success = false, Message = ex.Message }; }
    }

    private async Task<ApiResponse<T>> PostAsync<TBody, T>(string url, TBody body)
    {
        try { SetAuth(); return await ApiResponseReader.ReadAsync<T>(await httpClient.PostAsJsonAsync(url, body, JsonOptions)); }
        catch (Exception ex) { return new ApiResponse<T> { Success = false, Message = ex.Message }; }
    }

    private async Task<ApiResponse<T>> PutAsync<TBody, T>(string url, TBody body)
    {
        try { SetAuth(); return await ApiResponseReader.ReadAsync<T>(await httpClient.PutAsJsonAsync(url, body, JsonOptions)); }
        catch (Exception ex) { return new ApiResponse<T> { Success = false, Message = ex.Message }; }
    }

    private async Task<ApiResponse> DeleteAsync(string url)
    {
        try { SetAuth(); return await ApiResponseReader.ReadAsync(await httpClient.DeleteAsync(url)); }
        catch (Exception ex) { return new ApiResponse { Success = false, Message = ex.Message }; }
    }

    // Progress notes
    public Task<ApiResponse<IReadOnlyList<IpdClinicalNoteDto>>> GetClinicalNotesAsync(Guid id) => GetAsync<IReadOnlyList<IpdClinicalNoteDto>>(Url(id, "clinical"));
    public Task<ApiResponse<IpdClinicalNoteDto>> CreateClinicalNoteAsync(Guid id, SaveIpdClinicalNoteRequest r) => PostAsync<SaveIpdClinicalNoteRequest, IpdClinicalNoteDto>(Url(id, "clinical"), r);
    public Task<ApiResponse<IpdClinicalNoteDto>> UpdateClinicalNoteAsync(Guid id, Guid noteId, SaveIpdClinicalNoteRequest r) => PutAsync<SaveIpdClinicalNoteRequest, IpdClinicalNoteDto>(Url(id, "clinical", noteId), r);
    public Task<ApiResponse> DeleteClinicalNoteAsync(Guid id, Guid noteId) => DeleteAsync(Url(id, "clinical", noteId));

    // Nurse notes
    public Task<ApiResponse<IReadOnlyList<IpdNursingNoteDto>>> GetNursingNotesAsync(Guid id) => GetAsync<IReadOnlyList<IpdNursingNoteDto>>(Url(id, "nursing"));
    public Task<ApiResponse<IpdNursingNoteDto>> CreateNursingNoteAsync(Guid id, SaveIpdNursingNoteRequest r) => PostAsync<SaveIpdNursingNoteRequest, IpdNursingNoteDto>(Url(id, "nursing"), r);
    public Task<ApiResponse<IpdNursingNoteDto>> UpdateNursingNoteAsync(Guid id, Guid noteId, SaveIpdNursingNoteRequest r) => PutAsync<SaveIpdNursingNoteRequest, IpdNursingNoteDto>(Url(id, "nursing", noteId), r);
    public Task<ApiResponse> DeleteNursingNoteAsync(Guid id, Guid noteId) => DeleteAsync(Url(id, "nursing", noteId));

    // Temperature chart
    public Task<ApiResponse<IReadOnlyList<IpdTemperatureEntryDto>>> GetTemperatureEntriesAsync(Guid id) => GetAsync<IReadOnlyList<IpdTemperatureEntryDto>>(Url(id, "temperature"));
    public Task<ApiResponse<IpdTemperatureEntryDto>> CreateTemperatureEntryAsync(Guid id, SaveIpdTemperatureEntryRequest r) => PostAsync<SaveIpdTemperatureEntryRequest, IpdTemperatureEntryDto>(Url(id, "temperature"), r);
    public Task<ApiResponse<IpdTemperatureEntryDto>> UpdateTemperatureEntryAsync(Guid id, Guid noteId, SaveIpdTemperatureEntryRequest r) => PutAsync<SaveIpdTemperatureEntryRequest, IpdTemperatureEntryDto>(Url(id, "temperature", noteId), r);
    public Task<ApiResponse> DeleteTemperatureEntryAsync(Guid id, Guid noteId) => DeleteAsync(Url(id, "temperature", noteId));

    // Monitoring chart
    public Task<ApiResponse<IReadOnlyList<IpdMonitoringEntryDto>>> GetMonitoringEntriesAsync(Guid id) => GetAsync<IReadOnlyList<IpdMonitoringEntryDto>>(Url(id, "monitoring"));
    public Task<ApiResponse<IpdMonitoringEntryDto>> CreateMonitoringEntryAsync(Guid id, SaveIpdMonitoringEntryRequest r) => PostAsync<SaveIpdMonitoringEntryRequest, IpdMonitoringEntryDto>(Url(id, "monitoring"), r);
    public Task<ApiResponse<IpdMonitoringEntryDto>> UpdateMonitoringEntryAsync(Guid id, Guid noteId, SaveIpdMonitoringEntryRequest r) => PutAsync<SaveIpdMonitoringEntryRequest, IpdMonitoringEntryDto>(Url(id, "monitoring", noteId), r);
    public Task<ApiResponse> DeleteMonitoringEntryAsync(Guid id, Guid noteId) => DeleteAsync(Url(id, "monitoring", noteId));

    // PV notes
    public Task<ApiResponse<IReadOnlyList<IpdPvExaminationDto>>> GetPvNotesAsync(Guid id) => GetAsync<IReadOnlyList<IpdPvExaminationDto>>(Url(id, "pv"));
    public Task<ApiResponse<IpdPvExaminationDto>> CreatePvNoteAsync(Guid id, SaveIpdPvExaminationRequest r) => PostAsync<SaveIpdPvExaminationRequest, IpdPvExaminationDto>(Url(id, "pv"), r);
    public Task<ApiResponse<IpdPvExaminationDto>> UpdatePvNoteAsync(Guid id, Guid noteId, SaveIpdPvExaminationRequest r) => PutAsync<SaveIpdPvExaminationRequest, IpdPvExaminationDto>(Url(id, "pv", noteId), r);
    public Task<ApiResponse> DeletePvNoteAsync(Guid id, Guid noteId) => DeleteAsync(Url(id, "pv", noteId));

    // Drug chart
    public Task<ApiResponse<IReadOnlyList<IpdMedicationChartEntryDto>>> GetMedicationEntriesAsync(Guid id) => GetAsync<IReadOnlyList<IpdMedicationChartEntryDto>>(Url(id, "medication"));
    public Task<ApiResponse<IpdMedicationChartEntryDto>> CreateMedicationEntryAsync(Guid id, SaveIpdMedicationChartEntryRequest r) => PostAsync<SaveIpdMedicationChartEntryRequest, IpdMedicationChartEntryDto>(Url(id, "medication"), r);
    public Task<ApiResponse<IpdMedicationChartEntryDto>> UpdateMedicationEntryAsync(Guid id, Guid noteId, SaveIpdMedicationChartEntryRequest r) => PutAsync<SaveIpdMedicationChartEntryRequest, IpdMedicationChartEntryDto>(Url(id, "medication", noteId), r);
    public Task<ApiResponse> DeleteMedicationEntryAsync(Guid id, Guid noteId) => DeleteAsync(Url(id, "medication", noteId));

    // Procedure records
    public Task<ApiResponse<IReadOnlyList<IpdProcedureRecordDto>>> GetProceduresAsync(Guid id) => GetAsync<IReadOnlyList<IpdProcedureRecordDto>>(Url(id, "procedure"));
    public Task<ApiResponse<IpdProcedureRecordDto>> CreateProcedureAsync(Guid id, SaveIpdProcedureRecordRequest r) => PostAsync<SaveIpdProcedureRecordRequest, IpdProcedureRecordDto>(Url(id, "procedure"), r);
    public Task<ApiResponse<IpdProcedureRecordDto>> UpdateProcedureAsync(Guid id, Guid noteId, SaveIpdProcedureRecordRequest r) => PutAsync<SaveIpdProcedureRecordRequest, IpdProcedureRecordDto>(Url(id, "procedure", noteId), r);
    public Task<ApiResponse> DeleteProcedureAsync(Guid id, Guid noteId) => DeleteAsync(Url(id, "procedure", noteId));

    // Lab result sets
    public Task<ApiResponse<IReadOnlyList<IpdLabResultSetDto>>> GetLabResultSetsAsync(Guid id) => GetAsync<IReadOnlyList<IpdLabResultSetDto>>(Url(id, "lab"));
    public Task<ApiResponse<IpdLabResultSetDto>> CreateLabResultSetAsync(Guid id, SaveIpdLabResultSetRequest r) => PostAsync<SaveIpdLabResultSetRequest, IpdLabResultSetDto>(Url(id, "lab"), r);
    public Task<ApiResponse<IpdLabResultSetDto>> ReplaceLabResultSetAsync(Guid id, Guid resultSetId, SaveIpdLabResultSetRequest r) => PutAsync<SaveIpdLabResultSetRequest, IpdLabResultSetDto>(Url(id, "lab", resultSetId), r);
    public Task<ApiResponse> DeleteLabResultSetAsync(Guid id, Guid resultSetId) => DeleteAsync(Url(id, "lab", resultSetId));
}
