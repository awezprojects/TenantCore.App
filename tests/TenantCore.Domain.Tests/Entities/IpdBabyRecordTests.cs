using FluentAssertions;
using TenantCore.Domain.Entities;
using TenantCore.Shared.Enums;

namespace TenantCore.Domain.Tests.Entities;

public class IpdBabyRecordTests
{
    private static readonly Guid AppId = Guid.NewGuid();
    private static readonly DateTime Born = new(2026, 11, 20, 3, 15, 0, DateTimeKind.Utc);

    private static IpdBabyRecord NewBaby(ModeOfBirth mode = ModeOfBirth.Normal, int order = 1) =>
        IpdBabyRecord.Create(AppId, Guid.NewGuid(), Guid.NewGuid(), order, Gender.Female, Born, 3100, mode, " 123456789012 ", true, Guid.NewGuid());

    [Fact]
    public void Create_SetsTenantMotherAndFacts()
    {
        var baby = NewBaby();

        baby.ApplicationId.Should().Be(AppId);
        baby.BabyOrder.Should().Be(1);
        baby.MctsNumber.Should().Be("123456789012");
        baby.HasCertificate.Should().BeFalse();
        baby.IsDeleted.Should().BeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    public void Create_OrderOutOfRange_Throws(int order)
        => ((Action)(() => NewBaby(order: order))).Should().Throw<InvalidOperationException>();

    [Fact]
    public void IssueCertificate_SetsNumberAndIssuer_AndASecondIssueThrows()
    {
        var baby = NewBaby();
        var issuer = Guid.NewGuid();

        baby.IssueCertificate("BC-2026-0001", issuer);

        baby.CertificateNumber.Should().Be("BC-2026-0001");
        baby.CertificateIssuedByUserId.Should().Be(issuer);
        baby.CertificateIssuedAt.Should().NotBeNull();
        ((Action)(() => baby.IssueCertificate("BC-2026-0002", issuer))).Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void IssueCertificate_StillBirth_Throws()
        => ((Action)(() => NewBaby(ModeOfBirth.StillBirth).IssueCertificate("BC-2026-0001", Guid.NewGuid())))
            .Should().Throw<InvalidOperationException>().WithMessage("*still birth*");

    [Fact]
    public void AfterIssue_CertifiedFactsAreLocked_ButMctsAndPrintTickCanChange()
    {
        var baby = NewBaby();
        baby.IssueCertificate("BC-2026-0001", Guid.NewGuid());

        ((Action)(() => baby.Update(Gender.Male, Born, 3100, ModeOfBirth.Normal, null, true, Guid.NewGuid())))
            .Should().Throw<InvalidOperationException>();
        ((Action)(() => baby.Update(Gender.Female, Born, 3300, ModeOfBirth.Normal, null, true, Guid.NewGuid())))
            .Should().Throw<InvalidOperationException>();

        baby.Update(Gender.Female, Born, 3100, ModeOfBirth.Normal, "999", false, Guid.NewGuid());
        baby.MctsNumber.Should().Be("999");
        baby.PrintOnCard.Should().BeFalse();
    }

    [Fact]
    public void Void_ClearsTheCertificate_KeepsTheTrace_AndAllowsReissue()
    {
        var baby = NewBaby();
        baby.IssueCertificate("BC-2026-0001", Guid.NewGuid());
        var admin = Guid.NewGuid();

        var voided = baby.VoidCertificate("  Wrong weight entered  ", admin);

        voided.Should().Be("BC-2026-0001");
        baby.HasCertificate.Should().BeFalse();
        baby.VoidedCertificateNumber.Should().Be("BC-2026-0001");
        baby.CertificateVoidReason.Should().Be("Wrong weight entered");
        baby.CertificateVoidedByUserId.Should().Be(admin);

        baby.Update(Gender.Female, Born, 3300, ModeOfBirth.Normal, null, true, Guid.NewGuid());   // unlocked
        baby.IssueCertificate("BC-2026-0007", Guid.NewGuid());
        baby.CertificateNumber.Should().Be("BC-2026-0007");
    }

    [Fact]
    public void Void_WithoutCertificate_Throws()
        => ((Action)(() => NewBaby().VoidCertificate("x", Guid.NewGuid()))).Should().Throw<InvalidOperationException>();

    [Fact]
    public void Delete_IsSoft_AndRefusedWhileCertified()
    {
        var certified = NewBaby();
        certified.IssueCertificate("BC-2026-0001", Guid.NewGuid());
        ((Action)(() => certified.MarkDeleted(Guid.NewGuid()))).Should().Throw<InvalidOperationException>();

        var baby = NewBaby();
        var deleter = Guid.NewGuid();
        baby.MarkDeleted(deleter);
        baby.IsDeleted.Should().BeTrue();
        baby.DeletedByUserId.Should().Be(deleter);
        ((Action)(() => baby.Update(Gender.Female, Born, 3000, ModeOfBirth.Normal, null, true, Guid.NewGuid())))
            .Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Counter_IsMonotonic()
    {
        var counter = ClinicDocumentNumberCounter.Create(AppId, ClinicDocumentType.BirthCertificate, 2026);

        new[] { counter.Next(), counter.Next(), counter.Next() }.Should().Equal(1, 2, 3);
        counter.LastSequence.Should().Be(3);
        counter.ApplicationId.Should().Be(AppId);
    }
}
