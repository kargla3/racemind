using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using RaceMind.Application.Abstractions.Garmin;

namespace RaceMind.Infrastructure.Garmin;

public sealed class GarminTokenProvider : IGarminTokenProvider
{
    private static readonly TimeSpan s_tokenLifetime = TimeSpan.FromHours(24);
    private static readonly TimeSpan s_refreshMargin = TimeSpan.FromMinutes(2);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IGarminCredentialStore _credentialStore;
    private readonly ISecretProtector _secretProtector;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<GarminTokenProvider> _logger;
    private readonly ConcurrentDictionary<string, CachedToken> _cache = new();
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();

    public GarminTokenProvider(
        IHttpClientFactory httpClientFactory,
        IGarminCredentialStore credentialStore,
        ISecretProtector secretProtector,
        TimeProvider timeProvider,
        ILogger<GarminTokenProvider> logger)
    {
        _httpClientFactory = httpClientFactory;
        _credentialStore = credentialStore;
        _secretProtector = secretProtector;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<string> GetAccessTokenAsync(string userId, CancellationToken cancellationToken)
    {
        GarminStoredCredential? credential = await _credentialStore.GetAsync(userId, cancellationToken);
        if (credential is null)
        {
            throw new GarminServiceException(GarminServiceFailure.InvalidCredentials);
        }

        RemoveStaleCacheEntries(userId, credential.CredentialVersion);
        string cacheKey = CreateCacheKey(userId, credential.CredentialVersion);
        if (TryGetValidToken(cacheKey, out string cachedToken))
        {
            return cachedToken;
        }

        SemaphoreSlim refreshLock = _locks.GetOrAdd(cacheKey, _ => new SemaphoreSlim(1, 1));
        await refreshLock.WaitAsync(cancellationToken);
        try
        {
            if (TryGetValidToken(cacheKey, out cachedToken))
            {
                return cachedToken;
            }

            credential = await _credentialStore.GetAsync(userId, cancellationToken);
            if (credential is null)
            {
                throw new GarminServiceException(GarminServiceFailure.InvalidCredentials);
            }

            string apiKey = _secretProtector.Unprotect(credential.EncryptedApiKey, userId);
            string token = await RequestAccessTokenAsync(apiKey, cancellationToken);
            DateTimeOffset expiresAt = GetCacheExpiration(token);
            _cache[CreateCacheKey(userId, credential.CredentialVersion)] = new CachedToken(token, expiresAt);
            return token;
        }
        finally
        {
            refreshLock.Release();
        }
    }

    public Task<string> GetAccessTokenAsync(
        string userId,
        string apiKey,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new ArgumentException("The Garmin API key is required.", nameof(apiKey));
        }

        return RequestAccessTokenAsync(apiKey, cancellationToken);
    }

    private async Task<string> RequestAccessTokenAsync(string apiKey, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(HttpMethod.Post, "personalapitoken-service/personal-api/personal-api-key/token");
        request.Headers.Authorization = new AuthenticationHeaderValue("ApiKey", apiKey);

        HttpClient client = _httpClientFactory.CreateClient("GarminPersonal");
        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(exception, "Garmin token endpoint request failed.");
            throw new GarminServiceException(
                GarminServiceFailure.ProviderUnavailable,
                innerException: exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(exception, "Garmin token endpoint request timed out.");
            throw new GarminServiceException(
                GarminServiceFailure.ProviderUnavailable,
                innerException: exception);
        }

        using (response)
        {
            return await ReadAccessTokenAsync(response, cancellationToken);
        }
    }

    private static async Task<string> ReadAccessTokenAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {

        if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized)
        {
            throw new GarminServiceException(GarminServiceFailure.InvalidCredentials);
        }

        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            throw new GarminServiceException(
                GarminServiceFailure.RateLimited,
                response.Headers.RetryAfter?.Delta);
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new GarminServiceException(GarminServiceFailure.ProviderUnavailable);
        }

        string token = (await response.Content.ReadAsStringAsync(cancellationToken)).Trim();
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new GarminServiceException(GarminServiceFailure.InvalidProviderResponse);
        }

        return token;
    }

    private bool TryGetValidToken(string cacheKey, out string token)
    {
        if (_cache.TryGetValue(cacheKey, out CachedToken? cachedToken)
            && cachedToken.ExpiresAt > _timeProvider.GetUtcNow())
        {
            token = cachedToken.Value;
            return true;
        }

        _cache.TryRemove(cacheKey, out _);
        token = string.Empty;
        return false;
    }

    private DateTimeOffset GetCacheExpiration(string token)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        DateTimeOffset? tokenExpiration = ReadJwtExpiration(token);
        DateTimeOffset expiration = tokenExpiration ?? now.Add(s_tokenLifetime);
        return expiration - s_refreshMargin > now ? expiration - s_refreshMargin : now;
    }

    private void RemoveStaleCacheEntries(string userId, string currentCredentialVersion)
    {
        string prefix = $"{userId}:";
        foreach (string key in _cache.Keys)
        {
            if (key.StartsWith(prefix, StringComparison.Ordinal)
                && !key.Equals(CreateCacheKey(userId, currentCredentialVersion), StringComparison.Ordinal))
            {
                _cache.TryRemove(key, out _);
                _locks.TryRemove(key, out _);
            }
        }
    }

    private static string CreateCacheKey(string userId, string credentialVersion)
        => $"{userId}:{credentialVersion}";

    private static DateTimeOffset? ReadJwtExpiration(string token)
    {
        string[] parts = token.Split('.');
        if (parts.Length < 2)
        {
            return null;
        }

        try
        {
            string payload = parts[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
            using JsonDocument document = JsonDocument.Parse(Convert.FromBase64String(payload));
            if (!document.RootElement.TryGetProperty("exp", out JsonElement expiration)
                || !expiration.TryGetInt64(out long unixSeconds))
            {
                return null;
            }

            return DateTimeOffset.FromUnixTimeSeconds(unixSeconds);
        }
        catch (FormatException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record CachedToken(string Value, DateTimeOffset ExpiresAt);
}
