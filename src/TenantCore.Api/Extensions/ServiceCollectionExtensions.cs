using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using TenantCore.Api.Authentication;
using TenantCore.Api.Authorization;
using TenantCore.Shared.Authorization;

namespace TenantCore.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var jwtSection = configuration.GetSection("Jwt");
        var secret = jwtSection["Secret"] ?? throw new InvalidOperationException("JWT Secret not configured.");
        var key = Encoding.ASCII.GetBytes(secret);

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.RequireHttpsMetadata = !environment.IsDevelopment();
            options.SaveToken = true;
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = !string.IsNullOrEmpty(jwtSection["Issuer"]),
                ValidIssuer = jwtSection["Issuer"],
                ValidateAudience = !string.IsNullOrEmpty(jwtSection["Audience"]),
                ValidAudience = jwtSection["Audience"],
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero,
                // Map the 'role' claim properly from JWT
                RoleClaimType = "role",
                NameClaimType = "email"
            };
        })
        // "InternalService" — guards api/internal/* for the TenantCore.Admin portal only.
        // Added to the same builder chain, not the default scheme, so every existing
        // [Authorize] using JWT bearer auth is completely unaffected.
        .AddScheme<AuthenticationSchemeOptions, InternalServiceKeyAuthenticationHandler>(
            InternalServiceKeyAuthenticationHandler.SchemeName, options => { });

        // Register the handler that enforces per-clinic role checks via the app_roles JWT claim.
        services.AddSingleton<IAuthorizationHandler, ClinicRoleAuthorizationHandler>();
        // DEF-MR-11: same claim, checked across every clinic instead of one specific clinic.
        services.AddSingleton<IAuthorizationHandler, AnyClinicRoleAuthorizationHandler>();

        services.AddAuthorizationBuilder()
            // Any authenticated clinic user — no clinic-role check needed
            .AddPolicy(AuthPolicies.RequireAuthenticated, policy =>
                policy.RequireAuthenticatedUser())
            // Clinic Admin only — checked against the active X-Application-Id clinic
            .AddPolicy(AuthPolicies.RequireClinicAdmin, policy =>
                policy.RequireAuthenticatedUser()
                      .AddRequirements(new ClinicRoleRequirement(AppRoles.ClinicAdmin, AppRoles.SystemAdmin)))
            // Reception: register patients, create OPD/IPD — per-clinic check
            .AddPolicy(AuthPolicies.RequireReception, policy =>
                policy.RequireAuthenticatedUser()
                      .AddRequirements(new ClinicRoleRequirement(AppRoles.ReceptionRoles)))
            // Clinical: doctors + management — per-clinic check
            .AddPolicy(AuthPolicies.RequireClinical, policy =>
                policy.RequireAuthenticatedUser()
                      .AddRequirements(new ClinicRoleRequirement(AppRoles.ClinicalRoles)))
            // DEF-MR-11: same clinical roles, but across any of the user's clinics — for the
            // doctor's own global profile, which isn't scoped to one clinic.
            .AddPolicy(AuthPolicies.RequireAnyClinical, policy =>
                policy.RequireAuthenticatedUser()
                      .AddRequirements(new AnyClinicRoleRequirement(AppRoles.ClinicalRoles)))
            // All clinic staff: reception + clinical combined (e.g. OPD status updates)
            .AddPolicy(AuthPolicies.RequireClinicStaff, policy =>
                policy.RequireAuthenticatedUser()
                      .AddRequirements(new ClinicRoleRequirement(AppRoles.ClinicStaffRoles)))
            // ipd-clinical-flow D4: nursing notes, vitals, drug chart — per-clinic check
            .AddPolicy(AuthPolicies.RequireNursing, policy =>
                policy.RequireAuthenticatedUser()
                      .AddRequirements(new ClinicRoleRequirement(AppRoles.NursingRoles)))
            // ipd-clinical-flow D4: read/print IPD clinical data (adds Nurse + Receptionist)
            .AddPolicy(AuthPolicies.RequireIpdCareTeam, policy =>
                policy.RequireAuthenticatedUser()
                      .AddRequirements(new ClinicRoleRequirement(AppRoles.IpdCareTeamRoles)))
            // System Admin only — genuine cross-tenant platform operations (e.g. listing every
            // clinic). Role check only; no per-clinic route/header context to validate.
            .AddPolicy(AuthPolicies.RequireSystemAdmin, policy =>
                policy.RequireAuthenticatedUser()
                      .RequireRole(AppRoles.SystemAdmin));

        return services;
    }
}
