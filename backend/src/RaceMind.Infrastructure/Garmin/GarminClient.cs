using System.Net;
using System.Net.Http.Headers;
using RaceMind.Application.Abstractions.Garmin;

namespace RaceMind.Infrastructure.Garmin;

public sealed class GarminClient : IGarminClient
{
    private const string ActivityDetailsPath = "activity-service/activity/";
    private const string ActivityListPath = "activitylist-service/activities/search/activities";
    private const string ActivityDownloadPath = "download-service/files/activity/";
    private const string ActivityWorkoutsPath = "activity-service/activity/";
    private const string UserSettingsPath = "userprofile-service/userprofile/settings";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IGarminTokenProvider _tokenProvider;

    public GarminClient(IHttpClientFactory httpClientFactory, IGarminTokenProvider tokenProvider)
    {
        _httpClientFactory = httpClientFactory;
        _tokenProvider = tokenProvider;
    }

    public async Task<GarminSourceDocument> SearchActivitiesAsync(
        string userId,
        GarminActivitySearchRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateSearchRequest(request);

        string path = BuildSearchPath(request);
        return await SendDocumentAsync(
            userId,
            HttpMethod.Get,
            path,
            "listItem",
            "application/json",
            cancellationToken);
    }

    public Task<GarminSourceDocument> GetActivityDetailsAsync(
        string userId,
        string sourceActivityId,
        CancellationToken cancellationToken)
    {
        string activityId = ValidateActivityId(sourceActivityId);
        return SendDocumentAsync(
            userId,
            HttpMethod.Get,
            $"{ActivityDetailsPath}{activityId}",
            "details",
            "application/json",
            cancellationToken);
    }

    public Task<GarminSourceDocument> GetActivityWorkoutsAsync(
        string userId,
        string sourceActivityId,
        CancellationToken cancellationToken)
    {
        string activityId = ValidateActivityId(sourceActivityId);
        return SendDocumentAsync(
            userId,
            HttpMethod.Get,
            $"{ActivityWorkoutsPath}{activityId}/workouts",
            "workouts",
            "application/json",
            cancellationToken);
    }

    public Task<GarminSourceDocument> DownloadActivityAsync(
        string userId,
        string sourceActivityId,
        CancellationToken cancellationToken)
    {
        string activityId = ValidateActivityId(sourceActivityId);
        return SendDocumentAsync(
            userId,
            HttpMethod.Get,
            $"{ActivityDownloadPath}{activityId}",
            "original",
            "application/zip, application/x-zip-compressed, application/octet-stream",
            cancellationToken);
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

    private async Task<GarminSourceDocument> SendDocumentAsync(
        string userId,
        HttpMethod method,
        string path,
        string resourceKind,
        string accept,
        CancellationToken cancellationToken)
    {
        string accessToken = await _tokenProvider.GetAccessTokenAsync(userId, cancellationToken);
        HttpClient client = _httpClientFactory.CreateClient("GarminPersonal");
        using HttpRequestMessage request = new(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.Accept.ParseAdd(accept);

        try
        {
            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
            await EnsureSuccessAsync(response, cancellationToken);

            byte[] content = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            if (content.Length == 0)
            {
                throw new GarminServiceException(GarminServiceFailure.InvalidProviderResponse);
            }

            string? contentType = response.Content.Headers.ContentType?.MediaType;
            return new GarminSourceDocument(resourceKind, content, contentType);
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

    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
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

        await response.Content.LoadIntoBufferAsync(cancellationToken);
        throw new GarminServiceException(GarminServiceFailure.ProviderUnavailable);
    }

    private static string BuildSearchPath(GarminActivitySearchRequest request)
    {
        var parameters = new List<string>
        {
            $"start={request.Start}",
            $"limit={request.Limit}"
        };
        AddQueryParameter(parameters, "startDate", request.StartDate);
        AddQueryParameter(parameters, "endDate", request.EndDate);
        AddQueryParameter(parameters, "activityType", request.ActivityType);
        AddQueryParameter(parameters, "activitySubType", request.ActivitySubType);
        return $"{ActivityListPath}?{string.Join('&', parameters)}";
    }

    private static void AddQueryParameter(List<string> parameters, string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            parameters.Add($"{name}={Uri.EscapeDataString(value)}");
        }
    }

    private static void ValidateSearchRequest(GarminActivitySearchRequest request)
    {
        if (request.Start < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request.Start));
        }

        if (request.Limit <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request.Limit));
        }
    }

    private static string ValidateActivityId(string sourceActivityId)
    {
        if (string.IsNullOrWhiteSpace(sourceActivityId)
            || !long.TryParse(sourceActivityId, out long activityId)
            || activityId <= 0)
        {
            throw new ArgumentException("The Garmin activity ID must be a positive integer.", nameof(sourceActivityId));
        }

        return activityId.ToString();
    }
}
