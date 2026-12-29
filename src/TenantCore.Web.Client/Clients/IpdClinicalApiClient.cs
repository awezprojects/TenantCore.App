using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using TenantCore.Shared.Dtos.Auth;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Shared.Enums;
using TenantCore.Web.Client.Services;

namespace TenantCore.Web.Client.Clients;

public class IpdClinicalApiClient(HttpClient httpClient, AuthStateService authState) : IIpdClinicalApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private void SetAuth() =>
        httpClient.DefaultRequestHeaders.Authorization = string.IsNullOrEmpty(authState.AccessToken)
            ? null
            : new AuthenticationHeaderValue("Bearer", authState.AccessToken);

    private static string Base(Guid ipdRegistrationId) => $"api/ipd-registrations/{ipdRegistrationId}";

    private static ApiResponse<T> Fail<T>(Exception ex) => new() { Success = false, Message = ex.Message };

    public async Task<ApiResponse<IpdClinicalRecordDto>> GetClinicalRecordAsync(Guid ipdRegistrationId)
    {
        try { SetAuth(); return await ApiResponseReader.ReadAsync<IpdClinicalRecordDto>(await httpClient.GetAsync($"{Base(ipdRegistrationId)}/clinical-record")); }
        catch (Exception ex) { return Fail<IpdClinicalRecordDto>(ex); }
    }

    public async Task<ApiResponse<IpdClinicalRecordDto>> SaveClinicalRecordAsync(Guid ipdRegistrationId, SaveIpdClinicalRecordRequest request)
    {
        try { SetAuth(); return await ApiResponseReader.ReadAsync<IpdClinicalRecordDto>(await httpClient.PutAsJsonAsync($"{Base(ipdRegistrationId)}/clinical-record", request, JsonOptions)); }
        catch (Exception ex) { return Fail<IpdClinicalRecordDto>(ex); }
    }

    public async Task<ApiResponse<IpdClinicalRecordDto>> FinalizeClinicalRecordAsync(Guid ipdRegistrationId, FinalizeIpdClinicalRecordRequest request)
    {
        try { SetAuth(); return await ApiResponseReader.ReadAsync<IpdClinicalRecordDto>(await httpClient.PostAsJsonAsync($"{Base(ipdRegistrationId)}/clinical-record/finalize", request, JsonOptions)); }
        catch (Exception ex) { return Fail<IpdClinicalRecordDto>(ex); }
    }

    public async Task<ApiResponse<IpdClinicalRecordAddendumDto>> AddAddendumAsync(Guid ipdRegistrationId, AddIpdClinicalRecordAddendumRequest request)
    {
        try { SetAuth(); return await ApiResponseReader.ReadAsync<IpdClinicalRecordAddendumDto>(await httpClient.PostAsJsonAsync($"{Base(ipdRegistrationId)}/clinical-record/addenda", request, JsonOptions)); }
        catch (Exception ex) { return Fail<IpdClinicalRecordAddendumDto>(ex); }
    }

    public async Task<ApiResponse<IpdDischargeCardDto>> GetDischargeCardAsync(Guid ipdRegistrationId, DischargeCardType? type)
    {
        try
        {
            SetAuth();
            var url = $"{Base(ipdRegistrationId)}/discharge-card" + (type is null ? string.Empty : $"?type={type}");
            return await ApiResponseReader.ReadAsync<IpdDischargeCardDto>(await httpClient.GetAsync(url));
        }
        catch (Exception ex) { return Fail<IpdDischargeCardDto>(ex); }
    }

    // ── Babies + birth certificate ───────────────────────────────────────────

    public async Task<ApiResponse<IReadOnlyList<IpdBabyRecordDto>>> GetBabiesAsync(Guid ipdRegistrationId)
    {
        try { SetAuth(); return await ApiResponseReader.ReadAsync<IReadOnlyList<IpdBabyRecordDto>>(await httpClient.GetAsync($"{Base(ipdRegistrationId)}/babies")); }
        catch (Exception ex) { return Fail<IReadOnlyList<IpdBabyRecordDto>>(ex); }
    }

    public async Task<ApiResponse<IpdBabyRecordDto>> CreateBabyAsync(Guid ipdRegistrationId, CreateIpdBabyRecordRequest request)
    {
        try { SetAuth(); return await ApiResponseReader.ReadAsync<IpdBabyRecordDto>(await httpClient.PostAsJsonAsync($"{Base(ipdRegistrationId)}/babies", request, JsonOptions)); }
        catch (Exception ex) { return Fail<IpdBabyRecordDto>(ex); }
    }

    public async Task<ApiResponse<IpdBabyRecordDto>> UpdateBabyAsync(Guid ipdRegistrationId, Guid babyId, UpdateIpdBabyRecordRequest request)
    {
        try { SetAuth(); return await ApiResponseReader.ReadAsync<IpdBabyRecordDto>(await httpClient.PutAsJsonAsync($"{Base(ipdRegistrationId)}/babies/{babyId}", request, JsonOptions)); }
        catch (Exception ex) { return Fail<IpdBabyRecordDto>(ex); }
    }

    public async Task<ApiResponse> DeleteBabyAsync(Guid ipdRegistrationId, Guid babyId)
    {
        try { SetAuth(); return await ApiResponseReader.ReadAsync(await httpClient.DeleteAsync($"{Base(ipdRegistrationId)}/babies/{babyId}")); }
        catch (Exception ex) { return new ApiResponse { Success = false, Message = ex.Message }; }
    }

    public async Task<ApiResponse<BirthCertificateDto>> IssueBirthCertificateAsync(Guid ipdRegistrationId, Guid babyId)
    {
        try { SetAuth(); return await ApiResponseReader.ReadAsync<BirthCertificateDto>(await httpClient.PostAsync($"{Base(ipdRegistrationId)}/babies/{babyId}/certificate", null)); }
        catch (Exception ex) { return Fail<BirthCertificateDto>(ex); }
    }

    public async Task<ApiResponse> VoidBirthCertificateAsync(Guid ipdRegistrationId, Guid babyId, VoidBirthCertificateRequest request)
    {
        try { SetAuth(); return await ApiResponseReader.ReadAsync(await httpClient.PostAsJsonAsync($"{Base(ipdRegistrationId)}/babies/{babyId}/certificate/void", request, JsonOptions)); }
        catch (Exception ex) { return new ApiResponse { Success = false, Message = ex.Message }; }
    }

    // ── Documents ────────────────────────────────────────────────────────────

    public async Task<ApiResponse<IReadOnlyList<IpdDocumentDto>>> GetDocumentsAsync(Guid ipdRegistrationId)
    {
        try { SetAuth(); return await ApiResponseReader.ReadAsync<IReadOnlyList<IpdDocumentDto>>(await httpClient.GetAsync($"{Base(ipdRegistrationId)}/documents")); }
        catch (Exception ex) { return Fail<IReadOnlyList<IpdDocumentDto>>(ex); }
    }

    public async Task<ApiResponse<IpdDocumentDto>> UploadDocumentAsync(
        Guid ipdRegistrationId, Stream content, string fileName, string contentType, string displayName, DateTime recordedAtUtc)
    {
        try
        {
            SetAuth();
            using var form = new MultipartFormDataContent();
            var file = new StreamContent(content);
            file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            form.Add(file, "file", fileName);
            form.Add(new StringContent(displayName), "displayName");
            form.Add(new StringContent(DateTime.SpecifyKind(recordedAtUtc, DateTimeKind.Utc).ToString("O", System.Globalization.CultureInfo.InvariantCulture)), "recordedAt");
            return await ApiResponseReader.ReadAsync<IpdDocumentDto>(await httpClient.PostAsync($"{Base(ipdRegistrationId)}/documents", form));
        }
        catch (Exception ex) { return Fail<IpdDocumentDto>(ex); }
    }

    // Authenticated download (D9) — the bytes come through the API, never from a storage URL.
    public async Task<ApiResponse<(byte[] Bytes, string ContentType, string FileName)>> DownloadDocumentAsync(Guid ipdRegistrationId, Guid documentId)
    {
        try
        {
            SetAuth();
            var response = await httpClient.GetAsync($"{Base(ipdRegistrationId)}/documents/{documentId}/content");
            if (!response.IsSuccessStatusCode)
            {
                var error = await ApiResponseReader.ReadAsync(response);
                return new ApiResponse<(byte[], string, string)> { Success = false, Message = error.Message };
            }

            var bytes = await response.Content.ReadAsByteArrayAsync();
            var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
            var fileName = response.Content.Headers.ContentDisposition?.FileNameStar
                ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                ?? "document";
            return new ApiResponse<(byte[], string, string)> { Success = true, Data = (bytes, contentType, fileName) };
        }
        catch (Exception ex) { return new ApiResponse<(byte[], string, string)> { Success = false, Message = ex.Message }; }
    }

    public async Task<ApiResponse> DeleteDocumentAsync(Guid ipdRegistrationId, Guid documentId)
    {
        try { SetAuth(); return await ApiResponseReader.ReadAsync(await httpClient.DeleteAsync($"{Base(ipdRegistrationId)}/documents/{documentId}")); }
        catch (Exception ex) { return new ApiResponse { Success = false, Message = ex.Message }; }
    }

    // ── Discharge pack + clinic defaults ─────────────────────────────────────

    public async Task<ApiResponse<IpdDischargePackDto>> GetDischargePackAsync(Guid ipdRegistrationId, DischargePackSections sections, DateTime? fromUtc, DateTime? toUtc)
    {
        try
        {
            SetAuth();
            static string Iso(DateTime d) => Uri.EscapeDataString(DateTime.SpecifyKind(d, DateTimeKind.Utc).ToString("O", System.Globalization.CultureInfo.InvariantCulture));
            var url = $"{Base(ipdRegistrationId)}/discharge-pack?sections={(int)sections}"
                + (fromUtc is null ? "" : $"&fromUtc={Iso(fromUtc.Value)}")
                + (toUtc is null ? "" : $"&toUtc={Iso(toUtc.Value)}");
            return await ApiResponseReader.ReadAsync<IpdDischargePackDto>(await httpClient.GetAsync(url));
        }
        catch (Exception ex) { return Fail<IpdDischargePackDto>(ex); }
    }

    public async Task<ApiResponse<DischargePackDefaultsDto>> GetDischargePackDefaultsAsync()
    {
        try { SetAuth(); return await ApiResponseReader.ReadAsync<DischargePackDefaultsDto>(await httpClient.GetAsync("api/clinic-settings/discharge-pack-defaults")); }
        catch (Exception ex) { return Fail<DischargePackDefaultsDto>(ex); }
    }

    public async Task<ApiResponse<DischargePackDefaultsDto>> UpdateDischargePackDefaultsAsync(DischargePackSections sections)
    {
        try { SetAuth(); return await ApiResponseReader.ReadAsync<DischargePackDefaultsDto>(await httpClient.PutAsJsonAsync("api/clinic-settings/discharge-pack-defaults", new DischargePackDefaultsDto(sections), JsonOptions)); }
        catch (Exception ex) { return Fail<DischargePackDefaultsDto>(ex); }
    }
}
