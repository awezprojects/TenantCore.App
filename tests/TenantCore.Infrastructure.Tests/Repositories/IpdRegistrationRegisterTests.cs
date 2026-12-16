using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TenantCore.Domain.Entities;
using TenantCore.Infrastructure.Persistence;
using TenantCore.Infrastructure.Repositories;
using TenantCore.Shared.Enums;

namespace TenantCore.Infrastructure.Tests.Repositories;

/// <summary>
/// The admissions register behind "IPD Patients" and "IPD Registers → Admissions".
/// DEF-IPDC-05: a date range must list cancelled admissions too; "currently admitted" must not.
/// </summary>
public class IpdRegistrationRegisterTests : IDisposable
{
    private readonly string _dbName = Guid.NewGuid().ToString();
    private readonly Guid _appId = Guid.NewGuid();
    private readonly List<ClinicDbContext> _contexts = [];

    private ClinicDbContext NewContext()
    {
        var context = new ClinicDbContext(new DbContextOptionsBuilder<ClinicDbContext>().UseInMemoryDatabase(_dbName).Options);
        _contexts.Add(context);
        return context;
    }

    public void Dispose()
    {
        foreach (var c in _contexts) c.Dispose();
    }

    private static (Patient Patient, IpdRegistration Admission) Admission(Guid appId, string number)
    {
        var patient = Patient.Create(appId, "Sita", number, null, Gender.Female, "9876543210", null, null, null, null);
        var admission = IpdRegistration.Create(appId, patient.Id, Guid.NewGuid(), "Dr. Rao", number, null, null, null, null, 0, null);
        return (patient, admission);
    }

    private async Task<(IpdRegistration Admitted, IpdRegistration Discharged, IpdRegistration Cancelled)> SeedAsync()
    {
        var admitted = Admission(_appId, "IPD-1");
        var discharged = Admission(_appId, "IPD-2");
        discharged.Admission.Discharge(null);
        var cancelled = Admission(_appId, "IPD-3");
        cancelled.Admission.Cancel("Admitted by mistake");
        var otherClinic = Admission(Guid.NewGuid(), "IPD-9");

        var seed = NewContext();
        seed.AddRange(admitted.Patient, admitted.Admission, discharged.Patient, discharged.Admission,
            cancelled.Patient, cancelled.Admission, otherClinic.Patient, otherClinic.Admission);
        await seed.SaveChangesAsync();
        return (admitted.Admission, discharged.Admission, cancelled.Admission);
    }

    [Fact]
    public async Task DateRange_ListsEveryAdmissionInTheClinic_IncludingCancelled()
    {
        var (admitted, discharged, cancelled) = await SeedAsync();

        var rows = await new IpdRegistrationRepository(NewContext()).GetRegisterAsync(
            _appId, DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1), currentlyAdmitted: false, patientId: null);

        rows.Select(r => r.Id).Should().BeEquivalentTo([admitted.Id, discharged.Id, cancelled.Id]);
        rows.Single(r => r.Id == cancelled.Id).Status.Should().Be(IpdStatus.Cancelled);
    }

    [Fact]
    public async Task CurrentlyAdmitted_ListsOnlyAdmitted_NeverCancelledOrDischarged()
    {
        var (admitted, _, _) = await SeedAsync();

        var rows = await new IpdRegistrationRepository(NewContext()).GetRegisterAsync(
            _appId, null, null, currentlyAdmitted: true, patientId: null);

        rows.Should().ContainSingle().Which.Id.Should().Be(admitted.Id);
    }
}
