using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TenantCore.Application.Common.Exceptions;
using TenantCore.Application.Features.IpdClinicalRecords.Services;
using TenantCore.Application.Services;
using TenantCore.Shared.Dtos.Auth;

namespace TenantCore.Application.Tests.Features.IpdClinicalRecords.Services;

public class ClinicStaffNameResolverTests
{
    private readonly Mock<IAuthApplicationService> _auth = new();
    private readonly Guid _appId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();

    private ClinicStaffNameResolver CreateResolver() => new(_auth.Object, NullLogger<ClinicStaffNameResolver>.Instance);

    private void RosterReturns(params ClinicStaffDirectoryDto[] staff) =>
        _auth.Setup(a => a.GetClinicStaffDirectoryAsync(_appId, null, It.IsAny<CancellationToken>())).ReturnsAsync(staff.ToList());

    [Fact]
    public async Task UserOnRoster_ReturnsTrimmedFullName()
    {
        RosterReturns(new ClinicStaffDirectoryDto { UserId = _userId, FullName = "  Sr. Mary Joseph " });

        var name = await CreateResolver().GetDisplayNameAsync(_appId, _userId);

        name.Should().Be("Sr. Mary Joseph");
    }

    [Fact]
    public async Task UserNotOnRoster_ReturnsFallback()
    {
        RosterReturns(new ClinicStaffDirectoryDto { UserId = Guid.NewGuid(), FullName = "Someone Else" });

        var name = await CreateResolver().GetDisplayNameAsync(_appId, _userId);

        name.Should().Be(ClinicStaffNameResolver.FallbackName);
    }

    [Fact]
    public async Task AuthApiError_ReturnsFallbackInsteadOfThrowing()
    {
        _auth.Setup(a => a.GetClinicStaffDirectoryAsync(_appId, null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new AuthApiException(503, "Auth unavailable"));

        var name = await CreateResolver().GetDisplayNameAsync(_appId, _userId);

        name.Should().Be(ClinicStaffNameResolver.FallbackName);
    }

    [Fact]
    public async Task AuthUnreachable_ReturnsFallbackInsteadOfThrowing()
    {
        _auth.Setup(a => a.GetClinicStaffDirectoryAsync(_appId, null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("connection refused"));

        var name = await CreateResolver().GetDisplayNameAsync(_appId, _userId);

        name.Should().Be(ClinicStaffNameResolver.FallbackName);
    }

    [Fact]
    public async Task RepeatedCalls_FetchTheRosterOncePerClinic()
    {
        RosterReturns(new ClinicStaffDirectoryDto { UserId = _userId, FullName = "Dr. Rao" });
        var resolver = CreateResolver();

        await resolver.GetDisplayNameAsync(_appId, _userId);
        await resolver.GetDisplayNameAsync(_appId, Guid.NewGuid());

        _auth.Verify(a => a.GetClinicStaffDirectoryAsync(_appId, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EmptyUserId_ReturnsFallbackWithoutCallingAuth()
    {
        var name = await CreateResolver().GetDisplayNameAsync(_appId, Guid.Empty);

        name.Should().Be(ClinicStaffNameResolver.FallbackName);
        _auth.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task VeryLongName_IsTruncatedToTheColumnLength()
    {
        RosterReturns(new ClinicStaffDirectoryDto { UserId = _userId, FullName = new string('a', 300) });

        var name = await CreateResolver().GetDisplayNameAsync(_appId, _userId);

        name.Should().HaveLength(ClinicStaffNameResolver.MaxNameLength);
    }
}
