using TenantCore.Domain.Entities;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Shared.Enums;

namespace TenantCore.Application.Features.IpdNotes.Translators;

public static class IpdExtendedNoteTranslator
{
    public static IpdPvExaminationDto ToDto(IpdPvExamination e) => new(
        e.Id, e.IpdRegistrationId, e.RecordedAt, e.RecordedByName, e.CreatedAt, e.DoneByName,
        e.CervicalOs, e.Effacement, e.Station, e.Presentation, e.Membranes, e.Pelvis, e.Caput, e.Moulding, e.Others);

    public static IpdMedicationChartEntryDto ToDto(IpdMedicationChartEntry e) => new(
        e.Id, e.IpdRegistrationId, e.RecordedAt, e.RecordedByName, e.CreatedAt, e.MedicineId, e.DrugName, e.Dose, e.Route, e.SisterName);

    public static IpdProcedureRecordDto ToDto(IpdProcedureRecord e) => new(
        e.Id, e.IpdRegistrationId, e.RecordedAt, e.RecordedByName, e.CreatedAt, e.Notes,
        e.Items.OrderBy(i => i.Section).ThenBy(i => i.SortOrder)
            .Select(i => new IpdNoteItemDto(i.Section, i.Value, i.SortOrder)).ToList());

    public static IpdLabResultValueDto ToValueDto(IpdLabResult row)
    {
        var info = LabTestCatalogue.Get(row.TestCode);
        return new IpdLabResultValueDto(
            row.TestCode,
            row.TestCode == LabTestCode.Other ? row.TestName ?? "Other" : info.Name,
            row.Value,
            row.Unit ?? info.Unit);
    }

    /// <summary>Groups value rows into sets; values in catalogue order, sets in time order.</summary>
    public static IReadOnlyList<IpdLabResultSetDto> ToSetDtos(IEnumerable<IpdLabResult> rows) =>
        rows.GroupBy(r => r.ResultSetId)
            .Select(g =>
            {
                var first = g.OrderBy(r => r.CreatedAt).First();
                return new IpdLabResultSetDto(
                    g.Key, first.IpdRegistrationId, first.RecordedAt, first.RecordedByName, first.CreatedAt,
                    g.OrderBy(r => LabTestCatalogue.Order(r.TestCode)).ThenBy(r => r.TestName).Select(ToValueDto).ToList());
            })
            .OrderBy(s => s.RecordedAt)
            .ToList();
}
