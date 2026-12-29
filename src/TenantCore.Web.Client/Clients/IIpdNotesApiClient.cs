using TenantCore.Shared.Dtos.Auth;
using TenantCore.Shared.Dtos.IpdClinical;

namespace TenantCore.Web.Client.Clients;

/// <summary>ipd-clinical-flow: repeatable IPD notes and charts (api/ipd-registrations/{id}/notes/{type}).</summary>
public interface IIpdNotesApiClient
{
    Task<ApiResponse<IReadOnlyList<IpdClinicalNoteDto>>> GetClinicalNotesAsync(Guid ipdRegistrationId);
    Task<ApiResponse<IpdClinicalNoteDto>> CreateClinicalNoteAsync(Guid ipdRegistrationId, SaveIpdClinicalNoteRequest request);
    Task<ApiResponse<IpdClinicalNoteDto>> UpdateClinicalNoteAsync(Guid ipdRegistrationId, Guid noteId, SaveIpdClinicalNoteRequest request);
    Task<ApiResponse> DeleteClinicalNoteAsync(Guid ipdRegistrationId, Guid noteId);

    Task<ApiResponse<IReadOnlyList<IpdNursingNoteDto>>> GetNursingNotesAsync(Guid ipdRegistrationId);
    Task<ApiResponse<IpdNursingNoteDto>> CreateNursingNoteAsync(Guid ipdRegistrationId, SaveIpdNursingNoteRequest request);
    Task<ApiResponse<IpdNursingNoteDto>> UpdateNursingNoteAsync(Guid ipdRegistrationId, Guid noteId, SaveIpdNursingNoteRequest request);
    Task<ApiResponse> DeleteNursingNoteAsync(Guid ipdRegistrationId, Guid noteId);

    Task<ApiResponse<IReadOnlyList<IpdTemperatureEntryDto>>> GetTemperatureEntriesAsync(Guid ipdRegistrationId);
    Task<ApiResponse<IpdTemperatureEntryDto>> CreateTemperatureEntryAsync(Guid ipdRegistrationId, SaveIpdTemperatureEntryRequest request);
    Task<ApiResponse<IpdTemperatureEntryDto>> UpdateTemperatureEntryAsync(Guid ipdRegistrationId, Guid noteId, SaveIpdTemperatureEntryRequest request);
    Task<ApiResponse> DeleteTemperatureEntryAsync(Guid ipdRegistrationId, Guid noteId);

    Task<ApiResponse<IReadOnlyList<IpdMonitoringEntryDto>>> GetMonitoringEntriesAsync(Guid ipdRegistrationId);
    Task<ApiResponse<IpdMonitoringEntryDto>> CreateMonitoringEntryAsync(Guid ipdRegistrationId, SaveIpdMonitoringEntryRequest request);
    Task<ApiResponse<IpdMonitoringEntryDto>> UpdateMonitoringEntryAsync(Guid ipdRegistrationId, Guid noteId, SaveIpdMonitoringEntryRequest request);
    Task<ApiResponse> DeleteMonitoringEntryAsync(Guid ipdRegistrationId, Guid noteId);

    // Phase 3a
    Task<ApiResponse<IReadOnlyList<IpdPvExaminationDto>>> GetPvNotesAsync(Guid ipdRegistrationId);
    Task<ApiResponse<IpdPvExaminationDto>> CreatePvNoteAsync(Guid ipdRegistrationId, SaveIpdPvExaminationRequest request);
    Task<ApiResponse<IpdPvExaminationDto>> UpdatePvNoteAsync(Guid ipdRegistrationId, Guid noteId, SaveIpdPvExaminationRequest request);
    Task<ApiResponse> DeletePvNoteAsync(Guid ipdRegistrationId, Guid noteId);

    Task<ApiResponse<IReadOnlyList<IpdMedicationChartEntryDto>>> GetMedicationEntriesAsync(Guid ipdRegistrationId);
    Task<ApiResponse<IpdMedicationChartEntryDto>> CreateMedicationEntryAsync(Guid ipdRegistrationId, SaveIpdMedicationChartEntryRequest request);
    Task<ApiResponse<IpdMedicationChartEntryDto>> UpdateMedicationEntryAsync(Guid ipdRegistrationId, Guid noteId, SaveIpdMedicationChartEntryRequest request);
    Task<ApiResponse> DeleteMedicationEntryAsync(Guid ipdRegistrationId, Guid noteId);

    Task<ApiResponse<IReadOnlyList<IpdProcedureRecordDto>>> GetProceduresAsync(Guid ipdRegistrationId);
    Task<ApiResponse<IpdProcedureRecordDto>> CreateProcedureAsync(Guid ipdRegistrationId, SaveIpdProcedureRecordRequest request);
    Task<ApiResponse<IpdProcedureRecordDto>> UpdateProcedureAsync(Guid ipdRegistrationId, Guid noteId, SaveIpdProcedureRecordRequest request);
    Task<ApiResponse> DeleteProcedureAsync(Guid ipdRegistrationId, Guid noteId);

    Task<ApiResponse<IReadOnlyList<IpdLabResultSetDto>>> GetLabResultSetsAsync(Guid ipdRegistrationId);
    Task<ApiResponse<IpdLabResultSetDto>> CreateLabResultSetAsync(Guid ipdRegistrationId, SaveIpdLabResultSetRequest request);
    Task<ApiResponse<IpdLabResultSetDto>> ReplaceLabResultSetAsync(Guid ipdRegistrationId, Guid resultSetId, SaveIpdLabResultSetRequest request);
    Task<ApiResponse> DeleteLabResultSetAsync(Guid ipdRegistrationId, Guid resultSetId);
}
