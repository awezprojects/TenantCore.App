using System.Net;
using System.Text;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Moq.Protected;
using TenantCore.Application.Common.Exceptions;
using TenantCore.Application.Services;
using TenantCore.Infrastructure.ExternalServices;

namespace TenantCore.Infrastructure.Tests.ExternalServices;

/// <summary>
/// FND-SEC-01: Auth answers HTTP 200 even when it refuses (Success=false in the body). Remove, deactivate
/// and role change checked only the HTTP status, so "the last active Clinic Admin" refusal came back to
/// the UI as success while nothing changed. Every mutation must now surface Auth's refusal.
/// </summary>
public class AuthApplicationServiceBodyCheckTests
{
    private const string Refusal =
        "This user is the last active Clinic Admin. Assign another Clinic Admin before removing, deactivating, or changing this user's role.";

    private static AuthApplicationService Create(HttpStatusCode status, string body)
    {
        var handler = new Mock<HttpMessageHandler>();
        handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(() => new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });

        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient("AuthApi")).Returns(() => new HttpClient(handler.Object) { BaseAddress = new Uri("https://auth.test/") });

        return new AuthApplicationService(factory.Object, new HttpContextAccessor(), Mock.Of<IErrorLogger>(), NullLogger<AuthApplicationService>.Instance);
    }

    private static string Refused => $$"""{"success":false,"message":"{{Refusal}}"}""";

    public static IEnumerable<object[]> Mutations() =>
    [
        [(Func<AuthApplicationService, Task>)(s => s.ChangeUserRoleAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()))],
        [(Func<AuthApplicationService, Task>)(s => s.RemoveUserFromApplicationAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()))],
        [(Func<AuthApplicationService, Task>)(s => s.ToggleUserApplicationMappingAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), false))],
        [(Func<AuthApplicationService, Task>)(s => s.AssignUserToApplicationAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()))],
        [(Func<AuthApplicationService, Task>)(s => s.AddApplicationUserMappingAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()))],
        [(Func<AuthApplicationService, Task>)(s => s.ToggleApplicationStatusAsync(Guid.NewGuid(), Guid.NewGuid(), false))],
        [(Func<AuthApplicationService, Task>)(s => s.DeleteApplicationAsync(Guid.NewGuid()))],
    ];

    [Theory]
    [MemberData(nameof(Mutations))]
    public async Task RefusalInTheBody_IsRaised_WithAuthsMessage(Func<AuthApplicationService, Task> call)
    {
        var act = () => call(Create(HttpStatusCode.OK, Refused));

        // InvalidOperationException → 409 with this message in ExceptionHandlingMiddleware.
        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage(Refusal);
    }

    [Theory]
    [MemberData(nameof(Mutations))]
    public async Task SuccessInTheBody_Completes(Func<AuthApplicationService, Task> call)
    {
        var act = () => call(Create(HttpStatusCode.OK, """{"success":true,"message":"ok"}"""));

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task NonSuccessStatus_StillRaisesAuthApiException_WithoutTheUpstreamBody()
    {
        var act = () => Create(HttpStatusCode.Forbidden, "internal detail").ChangeUserRoleAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        var thrown = await act.Should().ThrowAsync<AuthApiException>();
        thrown.Which.Message.Should().NotContain("internal detail");
    }
}
