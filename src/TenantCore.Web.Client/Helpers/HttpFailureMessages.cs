using System.Net;

namespace TenantCore.Web.Client.Helpers;

/// <summary>
/// OBS-IPDC-09: the message shown when an Auth call fails with no readable body. The login page used
/// to show "Request failed with status TooManyRequests" when sign-in was rate limited. TenantCore.Auth
/// now sends a JSON message with its 429, but an empty body (an older Auth, or a proxy in between)
/// must still read like a sentence, not an enum name.
/// </summary>
public static class HttpFailureMessages
{
    public const string TooManyAttempts = "Too many attempts. Please wait a minute and try again.";
    public const string ServiceUnavailable = "The sign-in service is not responding right now. Please try again shortly.";

    public static string ForEmptyBody(HttpStatusCode status) => status switch
    {
        HttpStatusCode.TooManyRequests => TooManyAttempts,
        HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout => ServiceUnavailable,
        _ => $"Request failed (status {(int)status}). Please try again."
    };
}
