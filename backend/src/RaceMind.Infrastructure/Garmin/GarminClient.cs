using System.Net;
using System.Net.Http.Headers;
using RaceMind.Application.Abstractions.Garmin;

namespace RaceMind.Infrastructure.Garmin;

public sealed class GarminClient : IGarminClient
{
    private const string UserSettingsPath = "userprofile-service/userprofile/settings";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IGarminTokenProvider _tokenProvider;

    public GarminClient(IHttpClientFactory httpClientFactory, IGarminTokenProvider tokenProvider)
    {
        _httpClientFactory = httpClientFactory;
        _tokenProvider = tokenProvider;
    }

    public async Task TestConnectionAsync(
        string userId,
        string apiKey,
        CancellationToken cancellationToken)
    {
        string accessToken = await _tokenProvider.GetAccessTokenAsync(
            userId,
            apiKey,
            cancellationToken);
        await TestConnectionWithTokenAsync(accessToken, cancellationToken);
    }

    public async Task TestConnectionAsync(string userId, CancellationToken cancellationToken)
    {
        string accessToken = await _tokenProvider.GetAccessTokenAsync(userId, cancellationToken);
        await TestConnectionWithTokenAsync(accessToken, cancellationToken);
    }

    private async Task TestConnectionWithTokenAsync(
        string accessToken,
        CancellationToken cancellationToken)
    {
        HttpClient client = _httpClientFactory.CreateClient("GarminPersonal");
        using HttpRequestMessage request = new(HttpMethod.Get, UserSettingsPath);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        try
        {
            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return;
            }

            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            {
                throw new GarminServiceException(GarminServiceFailure.InvalidCredentials);
            }

            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                throw new GarminServiceException(
                    GarminServiceFailure.RateLimited,
                    response.Headers.RetryAfter?.Delta);
            }

            throw new GarminServiceException(GarminServiceFailure.ProviderUnavailable);
        }
        catch (HttpRequestException)
        {
            throw new GarminServiceException(GarminServiceFailure.ProviderUnavailable);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new GarminServiceException(GarminServiceFailure.ProviderUnavailable);
        }
    }
}
