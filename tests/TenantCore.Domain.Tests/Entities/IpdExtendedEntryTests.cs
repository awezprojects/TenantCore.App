using FluentAssertions;
using TenantCore.Domain.Entities;
using TenantCore.Shared.Enums;

namespace TenantCore.Domain.Tests.Entities;

public class IpdExtendedEntryTests
{
    private static readonly Guid AppId = Guid.NewGuid();
    private static readonly Guid RegistrationId = Guid.NewGuid();
    private static readonly DateTime At = new(2026, 11, 20, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void ProcedureRecord_ItemsCarryTheApplicationId_D12()
    {
        var record = IpdProcedureRecord.Create(AppId, RegistrationId, At, Guid.NewGuid(), "Dr. Rao", "Uneventful",
            [(HistoryItemType.ProcedureDone, "LSCS"), (HistoryItemType.Surgeon, "Dr. Rao"), (HistoryItemType.Anaesthetist, "Dr. Iyer")]);

        record.Items.Should().HaveCount(3);
        record.Items.Should().OnlyContain(i => i.ApplicationId == AppId && i.IpdProcedureRecordId == record.Id);
        record.Notes.Should().Be("Uneventful");
    }

    [Fact]
    public void ProcedureRecord_WithoutAProcedure_Throws()
        => ((Action)(() => IpdProcedureRecord.Create(AppId, RegistrationId, At, Guid.NewGuid(), "Dr. Rao", null,
            [(HistoryItemType.Surgeon, "Dr. Rao")]))).Should().Throw<InvalidOperationException>();

    [Fact]
    public void ProcedureRecord_ListNotOnAProcedure_Throws()
        => ((Action)(() => IpdProcedureRecord.Create(AppId, RegistrationId, At, Guid.NewGuid(), "Dr. Rao", null,
            [(HistoryItemType.ProcedureDone, "LSCS"), (HistoryItemType.Diagnosis, "x")]))).Should().Throw<InvalidOperationException>();

    [Fact]
    public void LabResult_TrimsAndKeepsTheSetId()
    {
        var setId = Guid.NewGuid();

        var row = IpdLabResult.Create(AppId, RegistrationId, At, Guid.NewGuid(), "Dr. Rao", setId, LabTestCode.Hb, null, " 11.2 ", "g/dL");

        row.ResultSetId.Should().Be(setId);
        row.Value.Should().Be("11.2");
        row.TestName.Should().BeNull();
        row.ApplicationId.Should().Be(AppId);
    }

    [Fact]
    public void MedicationEntry_StoresTheSnapshotAndOptionalFields()
    {
        var medicineId = Guid.NewGuid();

        var entry = IpdMedicationChartEntry.Create(AppId, RegistrationId, At, Guid.NewGuid(), "Sr. Mary", medicineId,
            " Inj. Ceftriaxone ", " 1 g ", " ", "Sr. Mary");

        entry.MedicineId.Should().Be(medicineId);
        entry.DrugName.Should().Be("Inj. Ceftriaxone");
        entry.Dose.Should().Be("1 g");
        entry.Route.Should().BeNull();
    }

    [Fact]
    public void PvExamination_BlankFindingsBecomeNull()
    {
        var pv = IpdPvExamination.Create(AppId, RegistrationId, At, Guid.NewGuid(), "Dr. Rao", "Dr. Rao",
            "4 cm", " ", "-1", null, null, null, null, null, null);

        pv.CervicalOs.Should().Be("4 cm");
        pv.Effacement.Should().BeNull();
        pv.Station.Should().Be("-1");
    }
}
