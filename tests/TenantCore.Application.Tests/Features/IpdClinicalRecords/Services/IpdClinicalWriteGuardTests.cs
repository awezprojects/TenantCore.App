using FluentAssertions;
using Moq;
using TenantCore.Application.Common;
using TenantCore.Application.Features.IpdClinicalRecords.Services;
using TenantCore.Domain.Entities;
using TenantCore.Domain.Exceptions;
using TenantCore.Domain.Interfaces;
using TenantCore.Shared.Enums;
using static TenantCore.Application.Tests.Features.IpdClinicalRecords.IpdClinicalTestData;

namespace TenantCore.Application.Tests.Features.IpdClinicalRecords.Services;

public class IpdClinicalWriteGuardTests
{
    private readonly Mock<IIpdRegistrationRepository> _registrations = new();
    private readonly Mock<IIpdClinicalRecordRepository> _records = new();
    private readonly Mock<IApplicationAccessValidator> _access = new();
    private readonly Guid _appId = Guid.NewGuid();

    public IpdClinicalWriteGuardTests()
    {
        _access.Setup(a => a.CanAccess(It.IsAny<Guid>())).Returns(true);
        _records.Setup(r => r.GetStatusesForRegistrationsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
    }

    private IpdClinicalWriteGuard CreateGuard() => new(_registrations.Object, _records.Object, _access.Object);

    private IpdRegistration Arrange(IpdStatus status = IpdStatus.Admitted, IpdClinicalRecordStatus? recordStatus = null)
    {
        var registration = NewRegistration(_appId, status: status);
        _registrations.Setup(r => r.GetForClinicAsync(registration.Id, _appId, It.IsAny<CancellationToken>())).ReturnsAsync(registration);
        if (recordStatus is { } s)
            _records.Setup(r => r.GetStatusesForRegistrationsAsync(It.IsAny<IEnumerable<Guid>>(), _appId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<Guid, IpdClinicalRecordStatus> { [registration.Id] = s });
        return registration;
    }

    [Theory]
    [InlineData(IpdClinicalWriteKind.Record)]
    [InlineData(IpdClinicalWriteKind.Note)]
    [InlineData(IpdClinicalWriteKind.Baby)]
    [InlineData(IpdClinicalWriteKind.Document)]
    public async Task Admitted_NoRecord_AllowsEveryWriteKind(IpdClinicalWriteKind kind)
    {
        var registration = Arrange();

        var result = await CreateGuard().EnsureWritableAsync(registration.Id, _appId, kind);

        result.Should().BeSameAs(registration);
    }

    [Fact]
    public async Task Discharged_DraftRecord_AllowsLateCharting()
    {
        var registration = Arrange(IpdStatus.Discharged, IpdClinicalRecordStatus.Draft);

        var result = await CreateGuard().EnsureWritableAsync(registration.Id, _appId, IpdClinicalWriteKind.Note);

        result.Should().BeSameAs(registration);
    }

    [Fact]
    public async Task RegistrationInAnotherClinicOrMissing_ThrowsNotFound()
    {
        _registrations.Setup(r => r.GetForClinicAsync(It.IsAny<Guid>(), _appId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IpdRegistration?)null);

        var act = () => CreateGuard().EnsureWritableAsync(Guid.NewGuid(), _appId, IpdClinicalWriteKind.Note);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Theory]
    [InlineData(IpdClinicalWriteKind.Record)]
    [InlineData(IpdClinicalWriteKind.Note)]
    [InlineData(IpdClinicalWriteKind.Document)]
    public async Task Cancelled_BlocksEveryWriteKind(IpdClinicalWriteKind kind)
    {
        var registration = Arrange(IpdStatus.Cancelled);

        var act = () => CreateGuard().EnsureWritableAsync(registration.Id, _appId, kind);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*cancelled*");
    }

    [Theory]
    [InlineData(IpdClinicalWriteKind.Note)]
    [InlineData(IpdClinicalWriteKind.Baby)]
    public async Task FinalizedRecord_BlocksNotesAndBabies(IpdClinicalWriteKind kind)
    {
        var registration = Arrange(IpdStatus.Discharged, IpdClinicalRecordStatus.Finalized);

        var act = () => CreateGuard().EnsureWritableAsync(registration.Id, _appId, kind);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*finalized*");
    }

    [Fact]
    public async Task FinalizedRecord_StillAllowsDocuments_AndSkipsTheStatusLookup()
    {
        var registration = Arrange(IpdStatus.Discharged, IpdClinicalRecordStatus.Finalized);

        var result = await CreateGuard().EnsureWritableAsync(registration.Id, _appId, IpdClinicalWriteKind.Document);

        result.Should().BeSameAs(registration);
        _records.Verify(r => r.GetStatusesForRegistrationsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task NoAccessToClinic_ThrowsUnauthorized()
    {
        _access.Setup(a => a.CanAccess(_appId)).Returns(false);

        var act = () => CreateGuard().EnsureWritableAsync(Guid.NewGuid(), _appId, IpdClinicalWriteKind.Note);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }
}
