using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Moq;
using Moq.Protected;
using TenantCore.Api.Controllers;
using TenantCore.Infrastructure.ExternalServices;

namespace TenantCore.Api.Tests.Controllers;

/// <summary>
/// DEF-IPDC-10: Auth's sign-in limit was one bucket for everyone, partly because every login reaches
/// Auth from this proxy. Login and 2FA-validate now pass the browser's address plus the internal key
/// (Auth trusts the address only with the key). Nothing else gets them, and a browser-supplied
/// X-Client-IP is never relayed.
/// </summary>
public class AuthControllerClientIpTests
{
    private const string Key = "test-internal-key";

    private static (AuthController Controller, Func<HttpRequestMessage?> Sent) Build(string serviceKey = Key)
    {
        HttpRequestMessage? captured = null;
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Callback<HttpRequestMessage, CancellationToken>((r, _) => captured = r)
            .ReturnsAsync(() => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}") });

        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient("AuthApi")).Returns(new HttpClient(handler.Object) { BaseAddress = new Uri("https://auth.test") });

        var controller = new AuthController(factory.Object, Options.Create(new AuthInternalApiOptions { ServiceKey = serviceKey }));
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.7");
        controller.ControllerContext = new ControllerContext { HttpContext = context };
        return (controller, () => captured);
    }

    private static string? Header(HttpRequestMessage? request, string name)
        => request is not null && request.Headers.TryGetValues(name, out var values) ? values.Single() : null;

    [Fact]
    public async Task Login_ForwardsTheBrowserAddress_WithTheInternalKey()
    {
        var (controller, sent) = Build();
        controller.Request.Headers["X-Client-IP"] = "1.2.3.4";   // never relayed

        await controller.LoginAsync();

        Header(sent(), "X-Client-IP").Should().Be("203.0.113.7");
        Header(sent(), "X-Internal-Service-Key").Should().Be(Key);
    }

    [Fact]
    public async Task ValidateTwoFactor_ForwardsTheBrowserAddress()
    {
        var (controller, sent) = Build();

        await controller.ValidateTwoFactorAsync();

        Header(sent(), "X-Client-IP").Should().Be("203.0.113.7");
    }

    [Fact]
    public async Task OtherProxiedCalls_SendNeitherTheAddressNorTheKey()
    {
        var (controller, sent) = Build();

        await controller.RegisterAsync();

        Header(sent(), "X-Client-IP").Should().BeNull();
        Header(sent(), "X-Internal-Service-Key").Should().BeNull();
    }

    [Fact]
    public async Task Login_NoKeyConfigured_SendsNeither()
    {
        var (controller, sent) = Build(serviceKey: "");

        await controller.LoginAsync();

        Header(sent(), "X-Client-IP").Should().BeNull();
        Header(sent(), "X-Internal-Service-Key").Should().BeNull();
    }
}
