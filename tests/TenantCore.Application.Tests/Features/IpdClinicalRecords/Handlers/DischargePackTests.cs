using FluentAssertions;
using MediatR;
using Moq;
using TenantCore.Application.Common;
using TenantCore.Application.Features.ClinicSettings;
using TenantCore.Application.Features.IpdClinicalRecords.Handlers;
using TenantCore.Application.Features.IpdClinicalRecords.Queries;
using TenantCore.Application.Features.IpdNotes.Queries;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Exceptions;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Dtos.IpdClinical;
using TenantCore.Shared.Enums;
using static TenantCore.Application.Tests.Features.IpdClinicalRecords.IpdClinicalTestData;

namespace TenantCore.Application.Tests.Features.IpdClinicalRecords.Handlers;

public class GetIpdDischargePackHandlerTests
{
    private readonly Mock<ISender> _sender = new();
    private readonly Mock<IIpdRegistrationRepository> _registrations = new();
    private readonly Mock<IIpdClinicalRecordRepository> _records = new();
    private readonly Mock<IApplicationAccessValidator> _access = new();
    private readonly Guid _appId = Guid.NewGuid();

    public GetIpdDischargePackHandlerTests() => _access.Setup(a => a.CanAccess(It.IsAny<Guid>())).Returns(true);

    private GetIpdDischargePackHandler CreateHandler() => new(_sender.Object, _registrations.Object, _records.Object, _access.Object);

    [Fact]
    public async Task OnlyTheSelectedSectionsAreQueried_WithTheDateWindow()
    {
        var registration = NewRegistration(_appId);
        _registrations.Setup(r => r.GetForClinicAsync(registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(registration);
        var from = DateTime.UtcNow.AddDays(-2);
        var to = DateTime.UtcNow;
        _sender.Setup(s => s.Send(It.IsAny<GetIpdNursingNotesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<IpdNursingNoteDto> { new(Guid.NewGuid(), registration.Id, from, "x", from, "Sr. Mary", "Voided") });

        var pack = await CreateHandler().Handle(
            new GetIpdDischargePackQuery(registration.Id, _appId, DischargePackSections.NursingNotes, from, to), CancellationToken.None);

        pack.NursingNotes.Should().ContainSingle();
        pack.Card.Should().BeNull();
        pack.ClinicalNotes.Should().BeEmpty();
        _sender.Verify(s => s.Send(It.Is<GetIpdNursingNotesQuery>(q => q.FromUtc == from && q.ToUtc == to && q.ApplicationId == _appId), It.IsAny<CancellationToken>()), Times.Once);
        _sender.Verify(s => s.Send(It.IsAny<GetIpdClinicalNotesQuery>(), It.IsAny<CancellationToken>()), Times.Never);
        _sender.Verify(s => s.Send(It.IsAny<GetIpdDischargeCardQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CardSelected_ButNoRecordSaved_CardIsNullInsteadOfAnError()
    {
        var registration = NewRegistration(_appId);
        _registrations.Setup(r => r.GetForClinicAsync(registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(registration);
        _records.Setup(r => r.GetByRegistrationAsync(registration.Id, _appId, false, It.IsAny<CancellationToken>())).ReturnsAsync((IpdClinicalRecord?)null);

        var pack = await CreateHandler().Handle(
            new GetIpdDischargePackQuery(registration.Id, _appId, DischargePackSections.Card, null, null), CancellationToken.None);

        pack.Card.Should().BeNull();
        _sender.Verify(s => s.Send(It.IsAny<GetIpdDischargeCardQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AdmissionOfAnotherClinic_IsNotFound()
    {
        _registrations.Setup(r => r.GetForClinicAsync(It.IsAny<Guid>(), _appId, It.IsAny<CancellationToken>())).ReturnsAsync((IpdRegistration?)null);

        var act = () => CreateHandler().Handle(new GetIpdDischargePackQuery(Guid.NewGuid(), _appId, DischargePackSections.All, null, null), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(15, true)]
    [InlineData(511, true)]
    [InlineData(512, false)]
    public void Validator_SectionsMustBeKnownAndNotEmpty(int sections, bool valid)
        => new GetIpdDischargePackQueryValidator()
            .Validate(new GetIpdDischargePackQuery(Guid.NewGuid(), Guid.NewGuid(), (DischargePackSections)sections, null, null))
            .IsValid.Should().Be(valid);
}

public class DischargePackDefaultsTests
{
    private readonly Mock<IClinicFeatureFlagsRepository> _flags = new();
    private readonly Guid _appId = Guid.NewGuid();

    [Fact]
    public async Task NoFlagsRow_ReturnsTheSpecDefault_Q1()
    {
        _flags.Setup(f => f.GetByApplicationAsync(_appId, It.IsAny<CancellationToken>())).ReturnsAsync((ClinicFeatureFlags?)null);

        var dto = await new GetDischargePackDefaultsHandler(_flags.Object).Handle(new GetDischargePackDefaultsQuery(_appId), CancellationToken.None);

        dto.Sections.Should().Be(DischargePackSections.Card | DischargePackSections.ClinicalNotes |
                                 DischargePackSections.Investigations | DischargePackSections.Procedures);
    }

    [Fact]
    public async Task Update_NoRow_CreatesOne_AndKeepsAnExplicitNone()
    {
        _flags.Setup(f => f.GetByApplicationAsync(_appId, It.IsAny<CancellationToken>())).ReturnsAsync((ClinicFeatureFlags?)null);
        ClinicFeatureFlags? added = null;
        _flags.Setup(f => f.AddAsync(It.IsAny<ClinicFeatureFlags>(), It.IsAny<CancellationToken>()))
            .Callback<ClinicFeatureFlags, CancellationToken>((f, _) => added = f);

        var dto = await new UpdateDischargePackDefaultsHandler(_flags.Object).Handle(
            new UpdateDischargePackDefaultsCommand(_appId, DischargePackSections.None), CancellationToken.None);

        added!.ApplicationId.Should().Be(_appId);
        added.DischargePackDefaultSections.Should().Be(DischargePackSections.None);
        dto.Sections.Should().Be(DischargePackSections.None);
    }

    [Fact]
    public async Task Update_ExistingRow_ChangesOnlyThePackDefaults()
    {
        var existing = ClinicFeatureFlags.Create(_appId, prepaidOpdEnabled: false, billingEnabled: false);
        _flags.Setup(f => f.GetByApplicationAsync(_appId, It.IsAny<CancellationToken>())).ReturnsAsync(existing);

        await new UpdateDischargePackDefaultsHandler(_flags.Object).Handle(
            new UpdateDischargePackDefaultsCommand(_appId, DischargePackSections.Card | DischargePackSections.DrugChart), CancellationToken.None);

        existing.DischargePackDefaultSections.Should().Be(DischargePackSections.Card | DischargePackSections.DrugChart);
        existing.BillingEnabled.Should().BeFalse();
        existing.PrepaidOpdEnabled.Should().BeFalse();
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(511, true)]
    [InlineData(1024, false)]
    public void Validator_RejectsUnknownBits(int sections, bool valid)
        => new UpdateDischargePackDefaultsCommandValidator()
            .Validate(new UpdateDischargePackDefaultsCommand(Guid.NewGuid(), (DischargePackSections)sections))
            .IsValid.Should().Be(valid);
}
