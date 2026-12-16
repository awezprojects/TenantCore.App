using Microsoft.AspNetCore.Components.WebAssembly.Http;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json;
using TenantCore.Shared.Dtos.Auth;
using TenantCore.Web.Client.Helpers;
using TenantCore.Web.Client.Services;

namespace TenantCore.Web.Client.Clients;

/// <summary>
/// HTTP client implementation for Auth API in WebAssembly.
/// </summary>
public class AuthApiClient(HttpClient httpClient, AuthStateService authState) : IAuthApiClient
{
    private const string BaseRoute = "api/auth";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static void IncludeCookies(HttpRequestMessage request)
    {
        request.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
    }

    private void SetAuthorizationHeader(HttpRequestMessage request)
    {
        if (!string.IsNullOrEmpty(authState.AccessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", authState.AccessToken);
        }
    }

    public async Task<ApiResponse<LoginResponseDto>> LoginAsync(LoginRequestDto request)
    {
        try
        {
            using var requestMessage = new HttpRequestMessage(HttpMethod.Post, $"{BaseRoute}/login")
            {
                Content = JsonContent.Create(request, options: JsonOptions)
            };
            IncludeCookies(requestMessage);

            var response = await httpClient.SendAsync(requestMessage);
            return await HandleResponse<LoginResponseDto>(response);
        }
        catch (Exception ex)
        {
            return CreateErrorResponse<LoginResponseDto>($"Login failed: {ex.Message}");
        }
    }

    public async Task<ApiResponse<LoginResponseDto>> ValidateTwoFactorAsync(string tempToken, ValidateTwoFactorRequestDto request)
    {
        try
        {
            var requestMessage = new HttpRequestMessage(HttpMethod.Post, $"{BaseRoute}/2fa/validate-login")
            {
                Content = JsonContent.Create(request, options: JsonOptions)
            };
            requestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tempToken);
            IncludeCookies(requestMessage);

            var response = await httpClient.SendAsync(requestMessage);
            return await HandleResponse<LoginResponseDto>(response);
        }
        catch (Exception ex)
        {
            return CreateErrorResponse<LoginResponseDto>($"2FA validation failed: {ex.Message}");
        }
    }

    public async Task<ApiResponse<LoginResponseDto>> RefreshTokenAsync()
    {
        try
        {
            using var requestMessage = new HttpRequestMessage(HttpMethod.Post, $"{BaseRoute}/refresh");
            IncludeCookies(requestMessage);

            var response = await httpClient.SendAsync(requestMessage);
            return await HandleResponse<LoginResponseDto>(response);
        }
        catch (Exception ex)
        {
            return CreateErrorResponse<LoginResponseDto>($"Token refresh failed: {ex.Message}");
        }
    }

    public async Task<ApiResponse> LogoutAsync()
    {
        try
        {
            using var requestMessage = new HttpRequestMessage(HttpMethod.Post, $"{BaseRoute}/logout");
            SetAuthorizationHeader(requestMessage);
            IncludeCookies(requestMessage);

            var response = await httpClient.SendAsync(requestMessage);
            return await HandleBasicResponse(response);
        }
        catch (Exception ex)
        {
            return CreateBasicErrorResponse($"Logout failed: {ex.Message}");
        }
    }

    public async Task<ApiResponse> LogoutAllSessionsAsync()
    {
        try
        {
            using var requestMessage = new HttpRequestMessage(HttpMethod.Post, $"{BaseRoute}/logout-all");
            SetAuthorizationHeader(requestMessage);
            IncludeCookies(requestMessage);

            var response = await httpClient.SendAsync(requestMessage);
            return await HandleBasicResponse(response);
        }
        catch (Exception ex)
        {
            return CreateBasicErrorResponse($"Logout all sessions failed: {ex.Message}");
        }
    }

    public async Task<ApiResponse<UserProfileDto>> RegisterAsync(RegisterRequestDto request)
    {
        try
        {
            using var requestMessage = new HttpRequestMessage(HttpMethod.Post, $"{BaseRoute}/register")
            {
                Content = JsonContent.Create(request, options: JsonOptions)
            };
            IncludeCookies(requestMessage);

            var response = await httpClient.SendAsync(requestMessage);
            return await HandleResponse<UserProfileDto>(response);
        }
        catch (Exception ex)
        {
            return CreateErrorResponse<UserProfileDto>($"Registration failed: {ex.Message}");
        }
    }

    public async Task<ApiResponse> VerifyEmailAsync(Guid userId, string verificationCode)
    {
        try
        {
            // GET: TenantCore.Auth only exposes verify-email as a GET (the App forwards it as-is). A POST
            // here would be forwarded to that GET-only endpoint and always fail with 405.
            using var requestMessage = new HttpRequestMessage(
                HttpMethod.Get,
                $"{BaseRoute}/verify-email?userId={userId}&verificationCode={Uri.EscapeDataString(verificationCode)}");
            IncludeCookies(requestMessage);

            var response = await httpClient.SendAsync(requestMessage);
            return await HandleBasicResponse(response);
        }
        catch (Exception ex)
        {
            return CreateBasicErrorResponse($"Email verification failed: {ex.Message}");
        }
    }

    public async Task<ApiResponse> ResendEmailVerificationAsync(ResendEmailVerificationRequestDto request)
    {
        try
        {
            using var requestMessage = new HttpRequestMessage(HttpMethod.Post, $"{BaseRoute}/resend-email-verification")
            {
                Content = JsonContent.Create(request, options: JsonOptions)
            };
            IncludeCookies(requestMessage);

            var response = await httpClient.SendAsync(requestMessage);
            return await HandleBasicResponse(response);
        }
        catch (Exception ex)
        {
            return CreateBasicErrorResponse($"Resend verification failed: {ex.Message}");
        }
    }

    public async Task<ApiResponse> ResetPasswordAsync(Guid userId, ResetPasswordRequestDto request)
    {
        try
        {
            // FND-SEC-02: Auth binds the whole request from the body, so the user id goes there too.
            // It was only in the query string and arrived as Guid.Empty, so no reset could succeed.
            request.UserId = userId;
            using var requestMessage = new HttpRequestMessage(HttpMethod.Post, $"{BaseRoute}/reset-password")
            {
                Content = JsonContent.Create(request, options: JsonOptions)
            };
            IncludeCookies(requestMessage);

            var response = await httpClient.SendAsync(requestMessage);
            return await HandleBasicResponse(response);
        }
        catch (Exception ex)
        {
            return CreateBasicErrorResponse($"Password reset failed: {ex.Message}");
        }
    }

    public async Task<ApiResponse<UserProfileDto>> AcceptInvitationAsync(AcceptInvitationRequestDto request)
    {
        try
        {
            using var requestMessage = new HttpRequestMessage(HttpMethod.Post, $"{BaseRoute}/accept-invitation")
            {
                Content = JsonContent.Create(request, options: JsonOptions)
            };
            IncludeCookies(requestMessage);

            var response = await httpClient.SendAsync(requestMessage);
            return await HandleResponse<UserProfileDto>(response);
        }
        catch (Exception ex)
        {
            return CreateErrorResponse<UserProfileDto>($"Accept invitation failed: {ex.Message}");
        }
    }

    public async Task<ApiResponse<InvitationInfoDto>> GetInvitationInfoAsync(string token)
    {
        try
        {
            using var requestMessage = new HttpRequestMessage(HttpMethod.Get, $"{BaseRoute}/invitation/{Uri.EscapeDataString(token)}");
            IncludeCookies(requestMessage);

            var response = await httpClient.SendAsync(requestMessage);
            return await HandleResponse<InvitationInfoDto>(response);
        }
        catch (Exception ex)
        {
            return CreateErrorResponse<InvitationInfoDto>($"Invitation lookup failed: {ex.Message}");
        }
    }

    public async Task<ApiResponse<UserProfileDto>> GetUserByIdAsync(Guid userId)
    {
        try
        {
            using var requestMessage = new HttpRequestMessage(HttpMethod.Get, $"{BaseRoute}/user/{userId}");
            SetAuthorizationHeader(requestMessage);
            IncludeCookies(requestMessage);

            var response = await httpClient.SendAsync(requestMessage);
            return await HandleResponse<UserProfileDto>(response);
        }
        catch (Exception ex)
        {
            return CreateErrorResponse<UserProfileDto>($"Get user failed: {ex.Message}");
        }
    }

    public async Task<ApiResponse> DisableTwoFactorAsync(Guid userId, DisableTwoFactorRequestDto request)
    {
        try
        {
            using var requestMessage = new HttpRequestMessage(HttpMethod.Post, $"{BaseRoute}/2fa/disable/{userId}")
            {
                Content = JsonContent.Create(request, options: JsonOptions)
            };
            SetAuthorizationHeader(requestMessage);
            IncludeCookies(requestMessage);

            var response = await httpClient.SendAsync(requestMessage);
            return await HandleBasicResponse(response);
        }
        catch (Exception ex)
        {
            return CreateBasicErrorResponse($"Disable 2FA failed: {ex.Message}");
        }
    }

    public async Task<ApiResponse> ForgotPasswordAsync(ForgotPasswordRequestDto request)
    {
        try
        {
            using var requestMessage = new HttpRequestMessage(HttpMethod.Post, $"{BaseRoute}/forgot-password")
            {
                Content = JsonContent.Create(request, options: JsonOptions)
            };
            IncludeCookies(requestMessage);

            var response = await httpClient.SendAsync(requestMessage);
            return await HandleBasicResponse(response);
        }
        catch (Exception ex)
        {
            return CreateBasicErrorResponse($"Forgot password request failed: {ex.Message}");
        }
    }

    public async Task<ApiResponse> ChangePasswordAsync(Guid userId, ChangePasswordRequestDto request)
    {
        try
        {
            using var requestMessage = new HttpRequestMessage(HttpMethod.Post, $"{BaseRoute}/change-password/{userId}")
            {
                Content = JsonContent.Create(request, options: JsonOptions)
            };
            SetAuthorizationHeader(requestMessage);
            IncludeCookies(requestMessage);

            var response = await httpClient.SendAsync(requestMessage);
            return await HandleBasicResponse(response);
        }
        catch (Exception ex)
        {
            return CreateBasicErrorResponse($"Change password failed: {ex.Message}");
        }
    }

    public async Task<ApiResponse<EnableTwoFactorResponseDto>> EnableTwoFactorAsync(Guid userId)
    {
        try
        {
            using var requestMessage = new HttpRequestMessage(HttpMethod.Post, $"{BaseRoute}/2fa/enable/{userId}");
            SetAuthorizationHeader(requestMessage);
            IncludeCookies(requestMessage);

            var response = await httpClient.SendAsync(requestMessage);
            return await HandleResponse<EnableTwoFactorResponseDto>(response);
        }
        catch (Exception ex)
        {
            return CreateErrorResponse<EnableTwoFactorResponseDto>($"Enable 2FA failed: {ex.Message}");
        }
    }

    public async Task<ApiResponse> ConfirmEnableTwoFactorAsync(Guid userId, ValidateTwoFactorRequestDto request)
    {
        try
        {
            using var requestMessage = new HttpRequestMessage(HttpMethod.Post, $"{BaseRoute}/2fa/confirm/{userId}")
            {
                Content = JsonContent.Create(request, options: JsonOptions)
            };
            SetAuthorizationHeader(requestMessage);
            IncludeCookies(requestMessage);

            var response = await httpClient.SendAsync(requestMessage);
            return await HandleBasicResponse(response);
        }
        catch (Exception ex)
        {
            return CreateBasicErrorResponse($"Confirm 2FA failed: {ex.Message}");
        }
    }

    public async Task<ApiResponse<UserProfileDto>> UpdateUserProfileAsync(Guid userId, UpdateUserProfileRequestDto request)
    {
        try
        {
            using var requestMessage = new HttpRequestMessage(HttpMethod.Put, $"{BaseRoute}/user/{userId}/profile")
            {
                Content = JsonContent.Create(request, options: JsonOptions)
            };
            SetAuthorizationHeader(requestMessage);
            IncludeCookies(requestMessage);

            var response = await httpClient.SendAsync(requestMessage);
            return await HandleResponse<UserProfileDto>(response);
        }
        catch (Exception ex)
        {
            return CreateErrorResponse<UserProfileDto>($"Update profile failed: {ex.Message}");
        }
    }

    public async Task<ApiResponse> ActivateUserAsync(Guid userId)
    {
        try
        {
            using var requestMessage = new HttpRequestMessage(HttpMethod.Patch, $"{BaseRoute}/user/{userId}/activate");
            SetAuthorizationHeader(requestMessage);
            IncludeCookies(requestMessage);

            var response = await httpClient.SendAsync(requestMessage);
            return await HandleBasicResponse(response);
        }
        catch (Exception ex)
        {
            return CreateBasicErrorResponse($"Activate user failed: {ex.Message}");
        }
    }

    public async Task<ApiResponse> DeactivateUserAsync(Guid userId)
    {
        try
        {
            using var requestMessage = new HttpRequestMessage(HttpMethod.Patch, $"{BaseRoute}/user/{userId}/deactivate");
            SetAuthorizationHeader(requestMessage);
            IncludeCookies(requestMessage);

            var response = await httpClient.SendAsync(requestMessage);
            return await HandleBasicResponse(response);
        }
        catch (Exception ex)
        {
            return CreateBasicErrorResponse($"Deactivate user failed: {ex.Message}");
        }
    }

    public async Task<ApiResponse<List<UserSearchResultDto>>> SearchUsersByEmailAsync(string email, Guid? applicationId = null)
    {
        try
        {
            using var requestMessage = new HttpRequestMessage(HttpMethod.Get, $"{BaseRoute}/user/search?email={Uri.EscapeDataString(email)}" + (applicationId is { } appId ? $"&applicationId={appId}" : ""));
            SetAuthorizationHeader(requestMessage);
            IncludeCookies(requestMessage);

            var response = await httpClient.SendAsync(requestMessage);
            return await HandleResponse<List<UserSearchResultDto>>(response);
        }
        catch (Exception ex)
        {
            return CreateErrorResponse<List<UserSearchResultDto>>($"User search failed: {ex.Message}");
        }
    }

    public async Task<ApiResponse> AcceptExistingInvitationAsync(string token)
    {
        try
        {
            using var requestMessage = new HttpRequestMessage(HttpMethod.Get, $"{BaseRoute}/accept-existing-invitation?token={Uri.EscapeDataString(token)}");
            SetAuthorizationHeader(requestMessage);
            IncludeCookies(requestMessage);

            var response = await httpClient.SendAsync(requestMessage);
            return await HandleBasicResponse(response);
        }
        catch (Exception ex)
        {
            return CreateBasicErrorResponse($"Accept invitation failed: {ex.Message}");
        }
    }

    private static async Task<ApiResponse<T>> HandleResponse<T>(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();

        if (string.IsNullOrEmpty(content))
        {
            return new ApiResponse<T>
            {
                Success = response.IsSuccessStatusCode,
                // OBS-IPDC-09: was "Request failed with status TooManyRequests" on a rate-limited login.
                Message = response.IsSuccessStatusCode ? "Success" : HttpFailureMessages.ForEmptyBody(response.StatusCode)
            };
        }

        try
        {
            var result = await response.Content.ReadFromJsonAsync<ApiResponse<T>>();
            return result ?? new ApiResponse<T>
            {
                Success = false,
                Message = "Failed to deserialize response"
            };
        }
        catch
        {
            return new ApiResponse<T>
            {
                Success = false,
                Message = content
            };
        }
    }

    private static async Task<ApiResponse> HandleBasicResponse(HttpResponseMessage response)
    {
        try
        {
            var result = await response.Content.ReadFromJsonAsync<ApiResponse>();
            return result ?? new ApiResponse
            {
                Success = response.IsSuccessStatusCode,
                Message = response.IsSuccessStatusCode ? "Success" : HttpFailureMessages.ForEmptyBody(response.StatusCode)
            };
        }
        catch
        {
            return new ApiResponse
            {
                Success = response.IsSuccessStatusCode,
                Message = response.IsSuccessStatusCode ? "Success" : HttpFailureMessages.ForEmptyBody(response.StatusCode)
            };
        }
    }

    private static ApiResponse<T> CreateErrorResponse<T>(string message) => new()
    {
        Success = false,
        Message = message,
        Errors = [message]
    };

    private static ApiResponse CreateBasicErrorResponse(string message) => new()
    {
        Success = false,
        Message = message,
        Errors = [message]
    };
}
