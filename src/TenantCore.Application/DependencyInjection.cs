using FluentValidation;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TenantCore.Application.Common;
using TenantCore.Application.Common.Behaviors;
using TenantCore.Application.Common.Workflow;
using TenantCore.Application.Features.IpdClinicalRecords.Services;
using TenantCore.Application.Features.IpdPayments.Services;
using TenantCore.Application.Features.Onboarding.Services;
using TenantCore.Application.Features.Subscriptions.Services;
using TenantCore.Application.Features.UsageBilling.Services;

namespace TenantCore.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
        });

        services.AddValidatorsFromAssembly(assembly);

        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ActionLoggingBehavior<,>));

        services.Configure<WorkflowOptions>(configuration.GetSection("Workflow"));
        services.Configure<OnboardingOptions>(configuration.GetSection("Onboarding"));

        // Dummy data manager — default false, so the internal seed/purge routes refuse with 403
        // until an environment explicitly turns them on (never Production).
        services.Configure<DummyDataOptions>(configuration.GetSection(DummyDataOptions.SectionName));

        services.AddScoped<IWorkflowEnqueuer, WorkflowEnqueuer>();
        services.AddScoped<IOnboardingSelfHealer, OnboardingSelfHealer>();
        services.AddScoped<IClinicPlanCatalog, ClinicPlanCatalog>();

        // Phase 2 — usage billing. Registered here because they are pure Application-layer rules.
        // (UsageBillingOptions is bound in Infrastructure DI, alongside its repository registrations.)
        services.AddScoped<ITrialTermRules, TrialTermRules>();
        services.AddScoped<IUsageBillingService, UsageBillingService>();
        services.AddScoped<IBillingContactResolver, BillingContactResolver>();

        // One home for Phase 1's "at most one open clinic link" rule, so a renewal, an admin-assigned
        // plan, a wallet top-up and the registration fee all supersede identically.
        services.AddScoped<IPaymentLinkSuperseder, PaymentLinkSuperseder>();

        // IPD room-charge engine — shared by the live Provisional Bill query and the
        // discharge-time Final Bill finalize command (ipd-billing-deposit-completion).
        services.AddScoped<IIpdBillCalculator, IpdBillCalculator>();

        // ipd-clinical-flow: the single IPD clinical edit-window rule (D6) and the server-side
        // author-name lookup used by every clinical write (D13).
        services.AddScoped<IIpdClinicalWriteGuard, IpdClinicalWriteGuard>();
        services.AddScoped<IIpdAdmissionReadGuard, IpdAdmissionReadGuard>();
        services.AddScoped<IClinicStaffNameResolver, ClinicStaffNameResolver>();

        return services;
    }
}
