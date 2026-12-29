namespace TenantCore.Api.Extensions;

/// <summary>
/// Configuration problems that do not stop the API from starting but silently switch a feature off.
/// Each one is logged as an error at startup so it shows up in ApiErrorLogs and the Admin Log Explorer
/// (ADR-011) instead of being discovered in production. Secret values are never logged.
/// </summary>
public static class StartupConfigurationChecks
{
    public const string ServiceKeyPath = "AuthInternalApi:ServiceKey";

    public const string MissingServiceKeyMessage =
        "AuthInternalApi:ServiceKey is not configured. Clinic provisioning cannot call TenantCore.Auth, and the " +
        "login proxy cannot pass the browser's address, so every login through this API shares ONE sign-in " +
        "rate-limit bucket (DEF-IPDC-10 / FND-R3-01). Set it to the same value as TenantCore.Auth's InternalApi:ServiceKey.";

    /// <summary>FND-R3-01: returns true (and logs an error) when the internal service key is missing.</summary>
    public static bool ReportMissingInternalServiceKey(IConfiguration configuration, ILogger logger)
    {
        if (!string.IsNullOrWhiteSpace(configuration[ServiceKeyPath]))
            return false;

        logger.LogError(MissingServiceKeyMessage);
        return true;
    }
}
