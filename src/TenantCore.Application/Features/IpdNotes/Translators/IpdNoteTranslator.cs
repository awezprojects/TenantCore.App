using TenantCore.Domain.Entities;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Shared.Enums;

namespace TenantCore.Application.Features.IpdNotes.Translators;

public static class IpdNoteTranslator
{
    public static IpdClinicalNoteDto ToDto(IpdClinicalNote e) => new(
        e.Id, e.IpdRegistrationId, e.RecordedAt, e.RecordedByName, e.CreatedAt,
        e.SeenByDoctorName, e.GeneralCondition, e.TemperatureF, e.PulsePerMin, e.BpSystolic, e.BpDiastolic,
        e.Spo2Percent, e.Cvs, e.Rs,
        e.Items.OrderBy(i => i.Section).ThenBy(i => i.SortOrder)
            .Select(i => new IpdNoteItemDto(i.Section, i.Value, i.SortOrder)).ToList());

    public static IpdNursingNoteDto ToDto(IpdNursingNote e) => new(
        e.Id, e.IpdRegistrationId, e.RecordedAt, e.RecordedByName, e.CreatedAt, e.SisterName, e.Note);

    public static IpdTemperatureEntryDto ToDto(IpdTemperatureEntry e) => new(
        e.Id, e.IpdRegistrationId, e.RecordedAt, e.RecordedByName, e.CreatedAt, e.SisterName, e.TemperatureF);

    public static IpdMonitoringEntryDto ToDto(IpdMonitoringEntry e) => new(
        e.Id, e.IpdRegistrationId, e.RecordedAt, e.RecordedByName, e.CreatedAt, e.SisterName,
        e.BpSystolic, e.BpDiastolic, e.PulsePerMin, e.Bleeding, e.UrineOutputMl, e.Spo2Percent, e.Other);

    public static IEnumerable<(HistoryItemType Section, string Value)> ToItems(IEnumerable<SaveIpdNoteItem>? items)
        => (items ?? []).Select(i => (i.Section, i.Value));
}
