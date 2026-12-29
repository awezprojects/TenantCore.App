using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TenantCore.Domain.Entities;
using TenantCore.Infrastructure.Persistence;
using TenantCore.Infrastructure.Repositories;
using TenantCore.Shared.Enums;

namespace TenantCore.Infrastructure.Tests.Repositories;

public class IpdBabyRecordRepositoryTests : IDisposable
{
    private readonly string _dbName = Guid.NewGuid().ToString();
    private readonly Guid _appId = Guid.NewGuid();
    private static readonly DateTime T0 = new(2026, 11, 10, 6, 0, 0, DateTimeKind.Utc);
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

    private static IpdRegistration NewAdmission(Guid appId, Patient patient)
    {
        var admission = IpdRegistration.Create(appId, patient.Id, Guid.NewGuid(), "Dr. Rao", "IPD-1", null, null, null, null, 0, null);
        typeof(IpdRegistration).GetProperty(nameof(IpdRegistration.Patient))!.SetValue(admission, patient);
        return admission;
    }

    private static IpdBabyRecord Baby(IpdRegistration admission, int order, DateTime born) =>
        IpdBabyRecord.Create(admission.ApplicationId, admission.Id, admission.PatientId, order, Gender.Female, born, 3000,
            ModeOfBirth.Normal, null, true, Guid.NewGuid());

    [Fact]
    public async Task Deliveries_OnlyThisClinicInRange_NotDeleted_WithTheMother()
    {
        var mother = Patient.Create(_appId, "Sita", "Devi", null, Gender.Female, "9876543210", null, null, null, null);
        var admission = NewAdmission(_appId, mother);
        var otherMother = Patient.Create(Guid.NewGuid(), "Other", "Clinic", null, Gender.Female, "9000000000", null, null, null, null);
        var otherClinicAdmission = NewAdmission(otherMother.ApplicationId, otherMother);

        var inRange = Baby(admission, 1, T0.AddDays(1));
        var deleted = Baby(admission, 2, T0.AddDays(1));
        deleted.MarkDeleted(Guid.NewGuid());
        var outOfRange = Baby(admission, 3, T0.AddDays(40));
        var otherClinic = Baby(otherClinicAdmission, 1, T0.AddDays(1));

        var seed = NewContext();
        seed.AddRange(mother, otherMother, admission, otherClinicAdmission, inRange, deleted, outOfRange, otherClinic);
        await seed.SaveChangesAsync();

        var rows = await new IpdBabyRecordRepository(NewContext()).GetDeliveriesInRangeAsync(T0, T0.AddDays(30), _appId);

        rows.Should().ContainSingle();
        rows[0].Baby.Id.Should().Be(inRange.Id);
        rows[0].Admission.Patient.FirstName.Should().Be("Sita");
    }

    [Fact]
    public async Task ListForRegistration_LeavesOutDeletedBabies_AndOtherClinics()
    {
        var mother = Patient.Create(_appId, "Sita", "Devi", null, Gender.Female, "9876543210", null, null, null, null);
        var admission = NewAdmission(_appId, mother);
        var first = Baby(admission, 1, T0);
        var second = Baby(admission, 2, T0);
        second.MarkDeleted(Guid.NewGuid());
        var seed = NewContext();
        seed.AddRange(mother, admission, first, second);
        await seed.SaveChangesAsync();
        var repository = new IpdBabyRecordRepository(NewContext());

        // DEF-IPDC-02: the create handler counts this list against the 9-baby limit.
        (await repository.ListForRegistrationAsync(admission.Id, _appId)).Should().ContainSingle(b => b.Id == first.Id);
        (await repository.ListForRegistrationAsync(admission.Id, Guid.NewGuid())).Should().BeEmpty();
    }

    [Fact]
    public async Task Counter_CreatesOnFirstUse_StagesTheIncrement_AndIsPerClinicAndYear()
    {
        var context = NewContext();
        var counters = new ClinicDocumentNumberCounterRepository(context);

        var first = await counters.NextAsync(_appId, ClinicDocumentType.BirthCertificate, 2026);
        var second = await counters.NextAsync(_appId, ClinicDocumentType.BirthCertificate, 2026);   // same unsaved counter
        var otherYear = await counters.NextAsync(_appId, ClinicDocumentType.BirthCertificate, 2027);
        var otherClinic = await counters.NextAsync(Guid.NewGuid(), ClinicDocumentType.BirthCertificate, 2026);

        new[] { first, second, otherYear, otherClinic }.Should().Equal(1, 2, 1, 1);
        (await NewContext().ClinicDocumentNumberCounters.CountAsync()).Should().Be(0, "NextAsync only stages — the caller saves");

        await context.SaveChangesAsync();
        var third = await new ClinicDocumentNumberCounterRepository(NewContext()).NextAsync(_appId, ClinicDocumentType.BirthCertificate, 2026);
        third.Should().Be(3);
    }
}
