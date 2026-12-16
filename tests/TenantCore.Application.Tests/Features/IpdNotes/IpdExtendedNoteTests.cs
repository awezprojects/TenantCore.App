using FluentAssertions;
using Moq;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdClinicalRecords.Services;
using TenantCore.Application.Features.IpdNotes.Commands;
using TenantCore.Application.Features.IpdNotes.Handlers;
using TenantCore.Application.Features.IpdNotes.Queries;
using TenantCore.Application.Features.IpdNotes.Translators;
using TenantCore.Application.Features.IpdNotes.Validators;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Exceptions;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Shared.Enums;
using static TenantCore.Application.Tests.Features.IpdClinicalRecords.IpdClinicalTestData;

namespace TenantCore.Application.Tests.Features.IpdNotes;

public class IpdExtendedNoteHandlerTests
{
    private readonly Mock<IIpdClinicalWriteGuard> _guard = new();
    private readonly Mock<IClinicStaffNameResolver> _names = new();
    private readonly Guid _appId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly IpdRegistration _registration;

    public IpdExtendedNoteHandlerTests()
    {
        _registration = NewRegistration(_appId);
        typeof(IpdRegistration).GetProperty(nameof(IpdRegistration.AdmissionDate))!.SetValue(_registration, DateTime.UtcNow.AddDays(-2));
        _guard.Setup(g => g.EnsureWritableAsync(_registration.Id, _appId, IpdClinicalWriteKind.Note, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_registration);
        _names.Setup(n => n.GetDisplayNameAsync(_appId, _userId, It.IsAny<CancellationToken>())).ReturnsAsync("Dr. Rao");
    }

    private DateTime During => _registration.AdmissionDate.AddHours(6);

    // ── Drug chart ───────────────────────────────────────────────────────────

    private static Medicine NewMedicine(Guid? applicationId, string name)
    {
        var medicine = (Medicine)Activator.CreateInstance(typeof(Medicine), nonPublic: true)!;
        typeof(Medicine).GetProperty(nameof(Medicine.Name))!.SetValue(medicine, name);
        typeof(Medicine).GetProperty(nameof(Medicine.ApplicationId))!.SetValue(medicine, applicationId);
        return medicine;
    }

    [Fact]
    public async Task Medication_PickedFromTheMaster_StoresTheMastersName()
    {
        var medicine = NewMedicine(null, "Inj. Ceftriaxone 1 g");
        var medicines = new Mock<IMedicineRepository>();
        medicines.Setup(m => m.GetByIdAsync(medicine.Id, It.IsAny<CancellationToken>())).ReturnsAsync(medicine);
        var repo = new Mock<IIpdEntryRepository<IpdMedicationChartEntry>>();
        IpdMedicationChartEntry? added = null;
        repo.Setup(r => r.AddAsync(It.IsAny<IpdMedicationChartEntry>(), It.IsAny<CancellationToken>()))
            .Callback<IpdMedicationChartEntry, CancellationToken>((e, _) => added = e);

        var dto = await new CreateIpdMedicationChartEntryHandler(_guard.Object, repo.Object, medicines.Object, _names.Object).Handle(
            new CreateIpdMedicationChartEntryCommand(_registration.Id, _appId, _userId,
                new SaveIpdMedicationChartEntryRequest(During, medicine.Id, "typed by client", "1 g", "IV", "Sr. Mary")),
            CancellationToken.None);

        added!.DrugName.Should().Be("Inj. Ceftriaxone 1 g");
        added.MedicineId.Should().Be(medicine.Id);
        dto.DrugName.Should().Be("Inj. Ceftriaxone 1 g");
    }

    [Fact]
    public async Task Medication_AnotherClinicsMedicine_IsRefused()
    {
        var foreign = NewMedicine(Guid.NewGuid(), "Their private drug");
        var medicines = new Mock<IMedicineRepository>();
        medicines.Setup(m => m.GetByIdAsync(foreign.Id, It.IsAny<CancellationToken>())).ReturnsAsync(foreign);
        var repo = new Mock<IIpdEntryRepository<IpdMedicationChartEntry>>();

        var act = () => new CreateIpdMedicationChartEntryHandler(_guard.Object, repo.Object, medicines.Object, _names.Object).Handle(
            new CreateIpdMedicationChartEntryCommand(_registration.Id, _appId, _userId,
                new SaveIpdMedicationChartEntryRequest(During, foreign.Id, "x", null, null, "Sr. Mary")),
            CancellationToken.None);

        await act.Should().ThrowAsync<DomainValidationException>();
        repo.Verify(r => r.AddAsync(It.IsAny<IpdMedicationChartEntry>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Medication_TypedDrug_NoMasterLookup()
    {
        var medicines = new Mock<IMedicineRepository>();
        var repo = new Mock<IIpdEntryRepository<IpdMedicationChartEntry>>();

        var dto = await new CreateIpdMedicationChartEntryHandler(_guard.Object, repo.Object, medicines.Object, _names.Object).Handle(
            new CreateIpdMedicationChartEntryCommand(_registration.Id, _appId, _userId,
                new SaveIpdMedicationChartEntryRequest(During, null, " Tab. Calcium ", null, "Oral", "Sr. Mary")),
            CancellationToken.None);

        dto.DrugName.Should().Be("Tab. Calcium");
        medicines.VerifyNoOtherCalls();
    }

    // ── Lab result sets ──────────────────────────────────────────────────────

    [Fact]
    public async Task LabCreate_OneRowPerValue_AllSharingANewSetId_WithCatalogueUnits()
    {
        var repo = new Mock<IIpdLabResultRepository>();
        var added = new List<IpdLabResult>();
        repo.Setup(r => r.AddAsync(It.IsAny<IpdLabResult>(), It.IsAny<CancellationToken>()))
            .Callback<IpdLabResult, CancellationToken>((e, _) => added.Add(e));

        var dto = await new CreateIpdLabResultSetHandler(_guard.Object, repo.Object, _names.Object).Handle(
            new CreateIpdLabResultSetCommand(_registration.Id, _appId, _userId, new SaveIpdLabResultSetRequest(During,
            [
                new SaveIpdLabResultValue(LabTestCode.Hb, null, "11.2"),
                new SaveIpdLabResultValue(LabTestCode.Platelets, null, "2.1"),
                new SaveIpdLabResultValue(LabTestCode.Other, "Serum ferritin", "18"),
                new SaveIpdLabResultValue(LabTestCode.Urea, null, "  ")
            ])), CancellationToken.None);

        added.Should().HaveCount(3);
        added.Select(a => a.ResultSetId).Distinct().Should().ContainSingle().Which.Should().Be(dto.ResultSetId);
        added.Should().OnlyContain(a => a.ApplicationId == _appId);
        dto.Values.Select(v => v.TestName).Should().Equal("Hb", "Platelets", "Serum ferritin");
        dto.Values[0].Unit.Should().Be("g/dL");
    }

    [Fact]
    public async Task LabReplace_SoftDeletesTheOldValues_AndKeepsTheSetId()
    {
        var setId = Guid.NewGuid();
        var old = IpdLabResult.Create(_appId, _registration.Id, During, _userId, "Dr. Rao", setId, LabTestCode.Hb, null, "9.8", "g/dL");
        var repo = new Mock<IIpdLabResultRepository>();
        repo.Setup(r => r.GetSetForRegistrationAsync(setId, _registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync([old]);
        var added = new List<IpdLabResult>();
        repo.Setup(r => r.AddAsync(It.IsAny<IpdLabResult>(), It.IsAny<CancellationToken>()))
            .Callback<IpdLabResult, CancellationToken>((e, _) => added.Add(e));

        var dto = await new ReplaceIpdLabResultSetHandler(_guard.Object, repo.Object, _names.Object).Handle(
            new ReplaceIpdLabResultSetCommand(_registration.Id, setId, _appId, _userId,
                new SaveIpdLabResultSetRequest(During, [new SaveIpdLabResultValue(LabTestCode.Hb, null, "10.1")])),
            CancellationToken.None);

        old.IsDeleted.Should().BeTrue();
        added.Should().ContainSingle().Which.ResultSetId.Should().Be(setId);
        dto.ResultSetId.Should().Be(setId);
        dto.Values.Should().ContainSingle(v => v.Value == "10.1");
    }

    [Fact]
    public async Task LabReplaceOrDelete_UnknownSet_ThrowsNotFound()
    {
        var repo = new Mock<IIpdLabResultRepository>();
        repo.Setup(r => r.GetSetForRegistrationAsync(It.IsAny<Guid>(), _registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        var replace = () => new ReplaceIpdLabResultSetHandler(_guard.Object, repo.Object, _names.Object).Handle(
            new ReplaceIpdLabResultSetCommand(_registration.Id, Guid.NewGuid(), _appId, _userId,
                new SaveIpdLabResultSetRequest(During, [new SaveIpdLabResultValue(LabTestCode.Hb, null, "10")])), CancellationToken.None);
        var delete = () => new DeleteIpdLabResultSetHandler(_guard.Object, repo.Object).Handle(
            new DeleteIpdLabResultSetCommand(_registration.Id, Guid.NewGuid(), _appId, _userId), CancellationToken.None);

        await replace.Should().ThrowAsync<NotFoundException>();
        await delete.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task LabDelete_SoftDeletesEveryRowOfTheSet()
    {
        var setId = Guid.NewGuid();
        var rows = new List<IpdLabResult>
        {
            IpdLabResult.Create(_appId, _registration.Id, During, _userId, "x", setId, LabTestCode.Hb, null, "10", null),
            IpdLabResult.Create(_appId, _registration.Id, During, _userId, "x", setId, LabTestCode.Tlc, null, "9000", null)
        };
        var repo = new Mock<IIpdLabResultRepository>();
        repo.Setup(r => r.GetSetForRegistrationAsync(setId, _registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(rows);

        await new DeleteIpdLabResultSetHandler(_guard.Object, repo.Object).Handle(
            new DeleteIpdLabResultSetCommand(_registration.Id, setId, _appId, _userId), CancellationToken.None);

        rows.Should().OnlyContain(r => r.IsDeleted);
        repo.Verify(r => r.Delete(It.IsAny<IpdLabResult>()), Times.Never);
    }

    [Fact]
    public void LabSets_AreGroupedPerSetAndOrderedByTime()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var rows = new[]
        {
            IpdLabResult.Create(_appId, _registration.Id, During.AddHours(5), _userId, "x", second, LabTestCode.Hb, null, "10.4", null),
            IpdLabResult.Create(_appId, _registration.Id, During, _userId, "x", first, LabTestCode.Tlc, null, "11000", null),
            IpdLabResult.Create(_appId, _registration.Id, During, _userId, "x", first, LabTestCode.Hb, null, "9.6", null)
        };

        var sets = IpdExtendedNoteTranslator.ToSetDtos(rows);

        sets.Select(s => s.ResultSetId).Should().Equal(first, second);
        sets[0].Values.Select(v => v.TestCode).Should().Equal(LabTestCode.Hb, LabTestCode.Tlc);   // catalogue order
    }

    // ── Procedure ────────────────────────────────────────────────────────────

    [Fact]
    public async Task ProcedureCreate_PersistsItemsWithTheTenant()
    {
        var repo = new Mock<IIpdEntryRepository<IpdProcedureRecord>>();
        IpdProcedureRecord? added = null;
        repo.Setup(r => r.AddAsync(It.IsAny<IpdProcedureRecord>(), It.IsAny<CancellationToken>()))
            .Callback<IpdProcedureRecord, CancellationToken>((e, _) => added = e);

        var dto = await new CreateIpdProcedureRecordHandler(_guard.Object, repo.Object, _names.Object).Handle(
            new CreateIpdProcedureRecordCommand(_registration.Id, _appId, _userId, new SaveIpdProcedureRecordRequest(During, "Uneventful",
                [new SaveIpdNoteItem(HistoryItemType.ProcedureDone, "LSCS"), new SaveIpdNoteItem(HistoryItemType.Surgeon, "Dr. Rao")])),
            CancellationToken.None);

        added!.Items.Should().OnlyContain(i => i.ApplicationId == _appId);
        dto.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task PvList_UsesTheSharedTenantFilteredListing()
    {
        var access = new Mock<IApplicationAccessValidator>();
        access.Setup(a => a.CanAccess(_appId)).Returns(true);
        var registrations = new Mock<IIpdRegistrationRepository>();
        registrations.Setup(r => r.ExistsForClinicAsync(_registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var repo = new Mock<IIpdEntryRepository<IpdPvExamination>>();
        repo.Setup(r => r.ListForRegistrationAsync(_registration.Id, _appId, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync([IpdPvExamination.Create(_appId, _registration.Id, During, _userId, "x", "Dr. Rao", "4 cm", null, null, null, null, null, null, null, null)]);

        var rows = await new GetIpdPvExaminationsHandler(repo.Object, new IpdAdmissionReadGuard(registrations.Object, access.Object)).Handle(
            new GetIpdPvExaminationsQuery(_registration.Id, _appId), CancellationToken.None);

        rows.Should().ContainSingle().Which.CervicalOs.Should().Be("4 cm");
    }
}

public class IpdExtendedNoteValidatorTests
{
    private static readonly DateTime At = new(2026, 11, 20, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Pv_NeedsAFinding_AndSafeText()
    {
        var v = new CreateIpdPvExaminationCommandValidator();
        CreateIpdPvExaminationCommand C(string? os, string? others = null) => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new SaveIpdPvExaminationRequest(At, "Dr. Rao", os, null, null, null, null, null, null, null, others));

        v.Validate(C("4 cm")).IsValid.Should().BeTrue();
        v.Validate(C(null)).IsValid.Should().BeFalse();
        v.Validate(C("<script>alert(1)</script>")).IsValid.Should().BeFalse();
        v.Validate(C("4 cm", new string('a', 1001))).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Lab_OneValuePerTest_OtherNeedsAName_AtLeastOneValue()
    {
        var v = new CreateIpdLabResultSetCommandValidator();
        CreateIpdLabResultSetCommand C(params SaveIpdLabResultValue[] values) =>
            new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new SaveIpdLabResultSetRequest(At, values));

        v.Validate(C(new(LabTestCode.Hb, null, "11.2"), new(LabTestCode.Other, "Ferritin", "18"), new(LabTestCode.Other, "B12", "300")))
            .IsValid.Should().BeTrue();
        v.Validate(C(new(LabTestCode.Hb, null, "11.2"), new(LabTestCode.Hb, null, "11.4"))).IsValid.Should().BeFalse();
        v.Validate(C(new SaveIpdLabResultValue(LabTestCode.Other, null, "18"))).IsValid.Should().BeFalse();
        v.Validate(C()).IsValid.Should().BeFalse();
        v.Validate(C(new SaveIpdLabResultValue(LabTestCode.Hb, null, "javascript:alert(1)"))).IsValid.Should().BeFalse();
        v.Validate(C(new SaveIpdLabResultValue((LabTestCode)500, null, "1"))).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Medication_RequiresDrugAndSister_RouteIsSafeText()
    {
        var v = new CreateIpdMedicationChartEntryCommandValidator();
        CreateIpdMedicationChartEntryCommand C(string drug, string? route, string sister) => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new SaveIpdMedicationChartEntryRequest(At, null, drug, "1 g", route, sister));

        v.Validate(C("Inj. Oxytocin", "IV", "Sr. Mary")).IsValid.Should().BeTrue();
        v.Validate(C("", "IV", "Sr. Mary")).IsValid.Should().BeFalse();
        v.Validate(C("Inj. Oxytocin", "IV", "")).IsValid.Should().BeFalse();
        v.Validate(C("Inj. Oxytocin", "<b>IV</b>", "Sr. Mary")).IsValid.Should().BeFalse();
        v.Validate(C("<img src=x onerror=alert(1)>", "IV", "Sr. Mary")).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Procedure_NeedsAProcedure_AndOnlyProcedureLists()
    {
        var v = new CreateIpdProcedureRecordCommandValidator();
        CreateIpdProcedureRecordCommand C(params SaveIpdNoteItem[] items) => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new SaveIpdProcedureRecordRequest(At, "Uneventful", items));

        v.Validate(C(new(HistoryItemType.ProcedureDone, "LSCS"), new(HistoryItemType.Anaesthetist, "Dr. Iyer"))).IsValid.Should().BeTrue();
        v.Validate(C(new SaveIpdNoteItem(HistoryItemType.Surgeon, "Dr. Rao"))).IsValid.Should().BeFalse();
        v.Validate(C(new(HistoryItemType.ProcedureDone, "LSCS"), new(HistoryItemType.Diagnosis, "x"))).IsValid.Should().BeFalse();
    }
}
