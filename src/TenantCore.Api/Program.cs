using Microsoft.AspNetCore.Mvc;
using Serilog;
using Serilog.Events;
using TenantCore.Api.Authentication;
using TenantCore.Api.Extensions;
using TenantCore.Api.Middleware;
using TenantCore.Application;
using TenantCore.Infrastructure;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithThreadId()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting TenantCore API");

    var builder = WebApplication.CreateBuilder(args);

    // appsettings.Local.json is gitignored — put real connection strings and
    // secrets there for local dev. Never commit real values to appsettings.json.
    builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.WithMachineName()
        .Enrich.WithThreadId()
        .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {CorrelationId} {Message:lj} {Properties:j}{NewLine}{Exception}"));

    builder.Services.AddControllers();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new() { Title = "TenantCore API", Version = "v1" });
        c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
        {
            Description = "JWT Authorization header using the Bearer scheme.",
            Name = "Authorization",
            In = Microsoft.OpenApi.Models.ParameterLocation.Header,
            Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
            Scheme = "Bearer"
        });
        c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
        {
            {
                new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                {
                    Reference = new Microsoft.OpenApi.Models.OpenApiReference
                    {
                        Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });
    });

    builder.Services.AddApplication(builder.Configuration);
    builder.Services.AddInfrastructure(builder.Configuration);
    builder.Services.AddJwtAuthentication(builder.Configuration, builder.Environment);
    builder.Services.Configure<InternalApiOptions>(builder.Configuration.GetSection("InternalApi"));

    builder.Services.AddHealthChecks()
        .AddSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")!);

    builder.Services.AddHttpContextAccessor();

    // Background/hosted-service errors → ApiErrorLogs (ReadFrom.Services picks the sink up). ADR-011.
    builder.Services.AddSingleton<Serilog.Core.ILogEventSink, TenantCore.Api.Logging.TableStorageErrorSink>();

    builder.Services.AddHttpClient("AuthApi", client =>
    {
        var authBaseUrl = builder.Configuration["AuthApi:BaseUrl"] ?? "https://localhost:7136/";
        client.BaseAddress = new Uri(authBaseUrl);
    });

    // Policy name reflects what it actually does — it is NOT a wildcard "allow everything"
    // policy, it's a fixed allow-list. Origins come from config (not hardcoded) so each
    // environment can have its own list without a code change; the two defaults below are the
    // local-dev Blazor WASM / Api ports, used only when the section is absent.
    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
        ?? ["http://localhost:5246", "https://localhost:7247"];

    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowedDevOrigins", policy =>
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .AllowCredentials());
    });

    var app = builder.Build();

    // FND-R3-01: a missing internal service key does not stop startup, but it switches off clinic
    // provisioning and the per-client sign-in limit — say so loudly in the error log.
    TenantCore.Api.Extensions.StartupConfigurationChecks.ReportMissingInternalServiceKey(app.Configuration, app.Logger);

    app.UseMiddleware<CorrelationIdMiddleware>();
    app.UseMiddleware<ApiRequestLoggingMiddleware>();   // ApiRequestLogs: failed, slow and data-changing requests (ADR-011)
    app.UseMiddleware<ExceptionHandlingMiddleware>();
    app.UseSerilogRequestLogging();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "TenantCore API v1"));
    }

    app.UseBlazorFrameworkFiles();

    // Serve static files. index.html must never be cached by the browser —
    // if it were cached from a time when an API route didn't exist yet, the browser
    // would keep serving the cached HTML for that URL even after the route is added,
    // and no server-side code would ever be reached.
    app.UseStaticFiles(new StaticFileOptions
    {
        OnPrepareResponse = ctx =>
        {
            if (ctx.File.Name.Equals("index.html", StringComparison.OrdinalIgnoreCase))
            {
                ctx.Context.Response.Headers["Cache-Control"] = "no-cache, no-store, must-revalidate";
                ctx.Context.Response.Headers["Pragma"]        = "no-cache";
                ctx.Context.Response.Headers["Expires"]       = "0";
            }
        }
    });

    app.UseCors("AllowedDevOrigins");
    app.UseAuthentication();
    app.UseMiddleware<ClinicContextMiddleware>();  // validates X-Application-Id header
    app.UseMiddleware<SubscriptionGuardMiddleware>();  // blocks clinic-scoped requests when the clinic has no active subscription
    app.UseMiddleware<BillingFeatureGuardMiddleware>();  // blocks billing routes when the clinic has disabled billing
    app.UseAuthorization();
    app.MapControllers();
    app.MapHealthChecks("/health");

    // DEF-OPD-17: an unmatched /api/* route used to fall through to the SPA's index.html (200
    // text/html) instead of a 404. More specific than the bare index.html fallback below, so
    // routing prefers this one for anything under /api.
    app.MapFallback("/api/{**path}", context =>
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        context.Response.ContentType = "application/problem+json";
        return context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = StatusCodes.Status404NotFound,
            Title = "Not Found",
            Detail = "The requested API route does not exist.",
            Instance = context.Request.Path
        });
    });
    app.MapFallbackToFile("index.html");

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
