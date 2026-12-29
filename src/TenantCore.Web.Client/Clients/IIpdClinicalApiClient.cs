using TenantCore.Shared.Dtos.Auth;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Shared.Enums;

namespace TenantCore.Web.Client.Clients;

/// <summary>ipd-clinical-flow: clinical record, addenda and discharge-card calls for one admission.</summary>
public interface IIpdClinicalApiClient
{
    Task<ApiResponse<IpdClinicalRecordDto>> GetClinicalRecordAsync(Guid ipdRegistrationId);
    Task<ApiResponse<IpdClinicalRecordDto>> SaveClinicalRecordAsync(Guid ipdRegistrationId, SaveIpdClinicalRecordRequest request);
    Task<ApiResponse<IpdClinicalRecordDto>> FinalizeClinicalRecordAsync(Guid ipdRegistrationId, FinalizeIpdClinicalRecordRequest request);
    Task<ApiResponse<IpdClinicalRecordAddendumDto>> AddAddendumAsync(Guid ipdRegistrationId, AddIpdClinicalRecordAddendumRequest request);
    Task<ApiResponse<IpdDischargeCardDto>> GetDischargeCardAsync(Guid ipdRegistrationId, DischargeCardType? type);

    // Babies + birth certificate (Phase 2)
    Task<ApiResponse<IReadOnlyList<IpdBabyRecordDto>>> GetBabiesAsync(Guid ipdRegistrationId);
    Task<ApiResponse<IpdBabyRecordDto>> CreateBabyAsync(Guid ipdRegistrationId, CreateIpdBabyRecordRequest request);
    Task<ApiResponse<IpdBabyRecordDto>> UpdateBabyAsync(Guid ipdRegistrationId, Guid babyId, UpdateIpdBabyRecordRequest request);
    Task<ApiResponse> DeleteBabyAsync(Guid ipdRegistrationId, Guid babyId);
    Task<ApiResponse<BirthCertificateDto>> IssueBirthCertificateAsync(Guid ipdRegistrationId, Guid babyId);
    Task<ApiResponse> VoidBirthCertificateAsync(Guid ipdRegistrationId, Guid babyId, VoidBirthCertificateRequest request);

    // Documents, discharge pack, pack defaults (Phase 3b)
    Task<ApiResponse<IReadOnlyList<IpdDocumentDto>>> GetDocumentsAsync(Guid ipdRegistrationId);
    Task<ApiResponse<IpdDocumentDto>> UploadDocumentAsync(Guid ipdRegistrationId, Stream content, string fileName, string contentType, string displayName, DateTime recordedAtUtc);
    Task<ApiResponse<(byte[] Bytes, string ContentType, string FileName)>> DownloadDocumentAsync(Guid ipdRegistrationId, Guid documentId);
    Task<ApiResponse> DeleteDocumentAsync(Guid ipdRegistrationId, Guid documentId);
    Task<ApiResponse<IpdDischargePackDto>> GetDischargePackAsync(Guid ipdRegistrationId, DischargePackSections sections, DateTime? fromUtc, DateTime? toUtc);
    Task<ApiResponse<DischargePackDefaultsDto>> GetDischargePackDefaultsAsync();
    Task<ApiResponse<DischargePackDefaultsDto>> UpdateDischargePackDefaultsAsync(DischargePackSections sections);
}
