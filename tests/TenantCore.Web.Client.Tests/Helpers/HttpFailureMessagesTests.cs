using System.Net;
using FluentAssertions;
using TenantCore.Web.Client.Helpers;

namespace TenantCore.Web.Client.Tests.Helpers;

/// <summary>OBS-IPDC-09: a rate-limited login showed "Request failed with status TooManyRequests".</summary>
public class HttpFailureMessagesTests
{
    [Fact]
    public void TooManyRequests_ReadsAsASentence()
        => HttpFailureMessages.ForEmptyBody(HttpStatusCode.TooManyRequests)
            .Should().Be("Too many attempts. Please wait a minute and try again.");

    [Theory]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.GatewayTimeout)]
    public void ServiceDown_SaysTryAgainShortly(HttpStatusCode status)
        => HttpFailureMessages.ForEmptyBody(status).Should().Be(HttpFailureMessages.ServiceUnavailable);

    [Fact]
    public void OtherStatus_NeverShowsTheEnumName()
        => HttpFailureMessages.ForEmptyBody(HttpStatusCode.InternalServerError)
            .Should().Be("Request failed (status 500). Please try again.").And.NotContain("InternalServerError");
}
