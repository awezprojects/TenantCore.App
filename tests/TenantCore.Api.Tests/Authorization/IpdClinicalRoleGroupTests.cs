using System.Security.Claims;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using TenantCore.Api.Authorization;
using TenantCore.Api.Middleware;
using TenantCore.Shared.Authorization;

namespace TenantCore.Api.Tests.Authorization;

/// <summary>
/// ipd-clinical-flow D4: the two new role groups behind RequireNursing / RequireIpdCareTeam,
/// evaluated through the real ClinicRoleAuthorizationHandler. Also pins that the existing groups
/// were NOT widened to include Nurse (they guard discharge, IPD reports, OPD status, …).
/// </summary>
public class IpdClinicalRoleGroupTests
{
    private static readonly Guid Clinic = Guid.NewGuid();

    [Theory]
    [InlineData(AppRoles.Nurse, true)]
    [InlineData(AppRoles.Doctor, true)]
    [InlineData(AppRoles.ClinicAdmin, true)]
    [InlineData(AppRoles.ClinicManager, true)]
    [InlineData(AppRoles.Receptionist, false)]
    [InlineData(AppRoles.Pharmacist, false)]
    public async Task NursingRoles(string role, bool expected)
        => (await RunAsync(AppRoles.NursingRoles, role)).HasSucceeded.Should().Be(expected);

    [Theory]
    [InlineData(AppRoles.Nurse, true)]
    [InlineData(AppRoles.Receptionist, true)]
    [InlineData(AppRoles.Doctor, true)]
    [InlineData(AppRoles.ClinicAdmin, true)]
    [InlineData(AppRoles.Pharmacist, false)]
    [InlineData(AppRoles.LabTechnician, false)]
    public async Task IpdCareTeamRoles(string role, bool expected)
        => (await RunAsync(AppRoles.IpdCareTeamRoles, role)).HasSucceeded.Should().Be(expected);

    [Fact]
    public async Task NurseRole_IsStillDeniedByTheExistingGroups()
    {
        (await RunAsync(AppRoles.ClinicStaffRoles, AppRoles.Nurse)).HasSucceeded.Should().BeFalse();
        (await RunAsync(AppRoles.ClinicalRoles, AppRoles.Nurse)).HasSucceeded.Should().BeFalse();
        (await RunAsync(AppRoles.ReceptionRoles, AppRoles.Nurse)).HasSucceeded.Should().BeFalse();
    }

    [Fact]
    public async Task NurseOfAnotherClinic_IsDenied()
        => (await RunAsync(AppRoles.NursingRoles, AppRoles.Nurse, roleClinic: Guid.NewGuid())).HasSucceeded.Should().BeFalse();

    private static async Task<AuthorizationHandlerContext> RunAsync(string[] requiredRoles, string userRole, Guid? roleClinic = null)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Items[ClinicContextMiddleware.ContextKey] = Clinic;
        var handler = new ClinicRoleAuthorizationHandler(new HttpContextAccessor { HttpContext = httpContext });

        var appRoles = JsonSerializer.Serialize(new[]
        {
            new { appId = roleClinic ?? Clinic, appName = "Test Clinic", roleId = Guid.NewGuid(), roleName = userRole }
        });
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim("app_roles", appRoles)], "Test"));

        var context = new AuthorizationHandlerContext([new ClinicRoleRequirement(requiredRoles)], user, resource: null);
        await handler.HandleAsync(context);
        return context;
    }
}
