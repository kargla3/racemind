using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RaceMind.Application.Abstractions.Authentication;

namespace RaceMind.Infrastructure.Authentication;

public sealed class FirebaseAuthenticationService : IAuthenticationService
{
    private readonly HttpClient _httpClient;
    private readonly string? _apiKey;
    private readonly TimeProvider _timeProvider;

    public FirebaseAuthenticationService(HttpClient httpClient, string? apiKey, TimeProvider timeProvider)
    {
        _httpClient = httpClient;
        _apiKey = apiKey;
        _timeProvider = timeProvider;
    }

    public Task<AuthenticationTokens> RegisterAsync(string email, string password, CancellationToken cancellationToken)
        => SendAsync("accounts:signUp", email, password, isRegistration: true, cancellationToken);

    public Task<AuthenticationTokens> LoginAsync(string email, string password, CancellationToken cancellationToken)
        => SendAsync("accounts:signInWithPassword", email, password, isRegistration: false, cancellationToken);

    private async Task<AuthenticationTokens> SendAsync(
        string operation,
        string email,
        string password,
        bool isRegistration,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
        {
            throw new AuthenticationServiceException(AuthenticationFailure.ProviderUnavailable);
        }

        try
        {
            // The leading "./" keeps the colon in the operation name from being parsed as a URI scheme.
            using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(
                $"./{operation}?key={Uri.EscapeDataString(_apiKey)}",
                new { email, password, returnSecureToken = true },
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                throw new AuthenticationServiceException(AuthenticationFailure.RateLimited, GetRetryAfter(response));
            }

            if ((int)response.StatusCode >= 500)
            {
                throw new AuthenticationServiceException(AuthenticationFailure.ProviderUnavailable);
            }

            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                throw new AuthenticationServiceException(AuthenticationFailure.ProviderUnavailable);
            }

            using Stream content = await response.Content.ReadAsStreamAsync(cancellationToken);
            using JsonDocument document = await JsonDocument.ParseAsync(content, cancellationToken: cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return ReadTokens(document.RootElement);
            }

            throw new AuthenticationServiceException(
                MapProviderError(document.RootElement, isRegistration),
                GetRetryAfter(response));
        }
        catch (JsonException)
        {
            throw new AuthenticationServiceException(AuthenticationFailure.InvalidProviderResponse);
        }
        catch (HttpRequestException)
        {
            throw new AuthenticationServiceException(AuthenticationFailure.ProviderUnavailable);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new AuthenticationServiceException(AuthenticationFailure.ProviderUnavailable);
        }
    }

    private TimeSpan? GetRetryAfter(HttpResponseMessage response)
    {
        if (response.Headers.RetryAfter?.Date is DateTimeOffset retryDate)
        {
            TimeSpan remaining = retryDate - _timeProvider.GetUtcNow();
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }

        return response.Headers.RetryAfter?.Delta;
    }

    private static AuthenticationTokens ReadTokens(JsonElement payload)
    {
        string? idToken = ReadString(payload, "idToken");
        string? refreshToken = ReadString(payload, "refreshToken");

        if (string.IsNullOrWhiteSpace(idToken)
            || string.IsNullOrWhiteSpace(refreshToken)
            || !int.TryParse(ReadString(payload, "expiresIn"), NumberStyles.None, CultureInfo.InvariantCulture,
                out int expiresIn)
            || expiresIn <= 0)
        {
            throw new AuthenticationServiceException(AuthenticationFailure.InvalidProviderResponse);
        }

        return new AuthenticationTokens(idToken, refreshToken, expiresIn);
    }

    private static AuthenticationFailure MapProviderError(JsonElement payload, bool isRegistration)
    {
        if (payload.ValueKind != JsonValueKind.Object || !payload.TryGetProperty("error", out JsonElement error))
        {
            return AuthenticationFailure.InvalidProviderResponse;
        }

        string? code = ReadString(error, "message")?.Split(':', 2)[0].Trim();
        return code switch
        {
            "EMAIL_EXISTS" when isRegistration => AuthenticationFailure.EmailAlreadyRegistered,
            "INVALID_EMAIL" when isRegistration => AuthenticationFailure.InvalidEmail,
            "WEAK_PASSWORD" or "PASSWORD_DOES_NOT_MEET_REQUIREMENTS" when isRegistration
                => AuthenticationFailure.RejectedPassword,
            "INVALID_EMAIL" or "EMAIL_NOT_FOUND" or "INVALID_PASSWORD" or "INVALID_LOGIN_CREDENTIALS"
                or "USER_DISABLED" when !isRegistration => AuthenticationFailure.InvalidCredentials,
            "TOO_MANY_ATTEMPTS_TRY_LATER" or "QUOTA_EXCEEDED" => AuthenticationFailure.RateLimited,
            "API_KEY_INVALID" or "INVALID_API_KEY" or "OPERATION_NOT_ALLOWED" or "PROJECT_NOT_FOUND"
                or "CONFIGURATION_NOT_FOUND" or "INTERNAL_ERROR" => AuthenticationFailure.ProviderUnavailable,
            _ => AuthenticationFailure.InvalidProviderResponse
        };
    }

    private static string? ReadString(JsonElement payload, string propertyName)
    {
        if (payload.ValueKind == JsonValueKind.Object
            && payload.TryGetProperty(propertyName, out JsonElement property)
            && property.ValueKind == JsonValueKind.String)
        {
            return property.GetString();
        }

        return null;
    }
}
