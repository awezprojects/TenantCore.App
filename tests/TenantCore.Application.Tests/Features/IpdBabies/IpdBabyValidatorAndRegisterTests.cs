using FluentAssertions;
using Moq;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdBabies.Commands;
using TenantCore.Application.Features.IpdBabies.Validators;
using TenantCore.Application.Features.IpdClinicalReports.Handlers;
using TenantCore.Application.Features.IpdClinicalReports.Queries;
using TenantCore.Application.Features.IpdClinicalReports.Validators;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Shared.Enums;
using static TenantCore.Application.Tests.Features.IpdClinicalRecords.IpdClinicalTestData;

namespace TenantCore.Application.Tests.Features.IpdBabies;

public class IpdBabyValidatorTests
{
    private static readonly DateTime Born = new(2026, 11, 20, 3, 0, 0, DateTimeKind.Utc);

    private static CreateIpdBabyRecordCommand Create(Gender sex = Gender.Female, int weight = 3100, string? mcts = "123456789012", ModeOfBirth mode = ModeOfBirth.Normal) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new CreateIpdBabyRecordRequest(sex, Born, weight, mode, mcts, true, true));

    private readonly CreateIpdBabyRecordCommandValidator _create = new();

    [Fact]
    public void ValidBaby_Passes() => _create.Validate(Create()).IsValid.Should().BeTrue();

    [Fact]
    public void Sex_MustBeMaleOrFemale()
    {
        _create.Validate(Create(Gender.Male)).IsValid.Should().BeTrue();
        _create.Validate(Create(Gender.Other)).IsValid.Should().BeFalse();
        _create.Validate(Create((Gender)99)).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData(299, false)]
    [InlineData(300, true)]
    [InlineData(6500, true)]
    [InlineData(6501, false)]
    public void Weight_Boundaries(int weight, bool valid) => _create.Validate(Create(weight: weight)).IsValid.Should().Be(valid);

    [Theory]
    [InlineData("12345A", false)]
    [InlineData("<script>", false)]
    [InlineData("123456789012345678901", false)]
    [InlineData("12345678901234567890", true)]
    [InlineData(null, true)]
    public void Mcts_DigitsOnlyUpTo20(string? mcts, bool valid) => _create.Validate(Create(mcts: mcts)).IsValid.Should().Be(valid);

    [Fact]
    public void UndefinedModeOfBirth_Fails() => _create.Validate(Create(mode: (ModeOfBirth)42)).IsValid.Should().BeFalse();

    [Fact]
    public void Update_SameRules()
    {
        var v = new UpdateIpdBabyRecordCommandValidator();
        UpdateIpdBabyRecordCommand U(int weight, Guid babyId) => new(Guid.NewGuid(), babyId, Guid.NewGuid(), Guid.NewGuid(),
            new UpdateIpdBabyRecordRequest(Gender.Female, Born, weight, ModeOfBirth.Normal, null, true));
        v.Validate(U(3000, Guid.NewGuid())).IsValid.Should().BeTrue();
        v.Validate(U(100, Guid.NewGuid())).IsValid.Should().BeFalse();
        v.Validate(U(3000, Guid.Empty)).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("Wrong weight entered", true)]
    [InlineData("", false)]
    [InlineData("<script>alert(1)</script>", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("<b>x</b>", false)]                     // DEF-IPDC-08: plain tags were accepted (204)
    [InlineData("</p>", false)]
    [InlineData("Weight < 300 g was a typo", true)]     // a bare comparison is not markup
    public void VoidReason(string reason, bool valid)
        => new VoidBirthCertificateCommandValidator()
            .Validate(new VoidBirthCertificateCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), reason))
            .IsValid.Should().Be(valid);

    [Fact]
    public void VoidReason_LengthLimit()
    {
        var v = new VoidBirthCertificateCommandValidator();
        v.Validate(new VoidBirthCertificateCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new string('a', 250))).IsValid.Should().BeTrue();
        v.Validate(new VoidBirthCertificateCommand(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new string('a', 251))).IsValid.Should().BeFalse();
    }
}

public class GetIpdDeliveryRegisterTests
{
    private readonly Guid _appId = Guid.NewGuid();

    [Fact]
    public async Task OneRowPerBaby_WithRecordedMotherAge_FallingBackToDob()
    {
        var babies = new Mock<IIpdBabyRecordRepository>();
        var records = new Mock<IIpdClinicalRecordRepository>();
        var access = new Mock<IApplicationAccessValidator>();
        access.Setup(a => a.CanAccess(_appId)).Returns(true);

        var withRecordedAge = NewRegistration(_appId);
        var withDob = NewRegistration(_appId, NewPatient(_appId, DateOnly.FromDateTime(DateTime.Today).AddYears(-24)));
        var born = DateTime.UtcNow.AddDays(-1);
        IpdBabyRecord Baby(IpdRegistration r, int order) =>
            IpdBabyRecord.Create(_appId, r.Id, r.PatientId, order, Gender.Female, born, 3000, ModeOfBirth.Lscs, null, true, Guid.NewGuid());
        babies.Setup(b => b.GetDeliveriesInRangeAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>(), _appId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([(Baby(withRecordedAge, 1), withRecordedAge), (Baby(withRecordedAge, 2), withRecordedAge), (Baby(withDob, 1), withDob)]);
        records.Setup(r => r.GetPatientAgesForRegistrationsAsync(It.IsAny<IEnumerable<Guid>>(), _appId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, int> { [withRecordedAge.Id] = 29 });

        var rows = await new GetIpdDeliveryRegisterHandler(babies.Object, records.Object, access.Object).Handle(
            new GetIpdDeliveryRegisterQuery(_appId, DateTime.UtcNow.AddDays(-30), DateTime.UtcNow), CancellationToken.None);

        rows.Should().HaveCount(3);
        rows.Where(r => r.IpdRegistrationId == withRecordedAge.Id).Should().OnlyContain(r => r.MotherAgeYears == 29);
        rows.Single(r => r.IpdRegistrationId == withDob.Id).MotherAgeYears.Should().Be(24);
        rows.Should().OnlyContain(r => r.MotherName == "Sita Devi" && r.MotherPhoneNumber == "9876543210");
    }

    [Fact]
    public void Validator_RangeRequiredOrderedAndCapped()
    {
        var v = new GetIpdDeliveryRegisterQueryValidator();
        var from = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        v.Validate(new GetIpdDeliveryRegisterQuery(_appId, from, from.AddDays(366))).IsValid.Should().BeTrue();
        v.Validate(new GetIpdDeliveryRegisterQuery(_appId, from, from.AddDays(367))).IsValid.Should().BeFalse();
        v.Validate(new GetIpdDeliveryRegisterQuery(_appId, from, from)).IsValid.Should().BeFalse();
        v.Validate(new GetIpdDeliveryRegisterQuery(Guid.Empty, from, from.AddDays(1))).IsValid.Should().BeFalse();
    }
}
