using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using TenantCore.Api.Extensions;

namespace TenantCore.Api.Tests.Extensions;

/// <summary>
/// FND-R3-01: App's base appsettings.json has an empty AuthInternalApi:ServiceKey. A deployment that
/// never sets it starts fine but silently shares one sign-in bucket for all users. It must be logged
/// as an error at startup, and the key value must never appear in the log.
/// </summary>
public class StartupConfigurationChecksTests
{
    private static IConfiguration Config(string? key) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { [StartupConfigurationChecks.ServiceKeyPath] = key })
        .Build();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void MissingKey_IsLoggedAsAnError(string? key)
    {
        var logger = new Mock<ILogger>();

        var missing = StartupConfigurationChecks.ReportMissingInternalServiceKey(Config(key), logger.Object);

        missing.Should().BeTrue();
        logger.Verify(l => l.Log(LogLevel.Error, It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, _) => v.ToString()!.Contains("AuthInternalApi:ServiceKey is not configured")),
            null, It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
    }

    [Fact]
    public void ConfiguredKey_LogsNothing()
    {
        var logger = new Mock<ILogger>();

        var missing = StartupConfigurationChecks.ReportMissingInternalServiceKey(Config("a-configured-secret"), logger.Object);

        missing.Should().BeFalse();
        logger.VerifyNoOtherCalls();
    }
}
