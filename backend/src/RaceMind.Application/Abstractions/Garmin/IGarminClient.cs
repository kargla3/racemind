namespace RaceMind.Application.Abstractions.Garmin;

public interface IGarminClient
{
    Task<GarminSourceDocument> SearchActivitiesAsync(
        string userId,
        GarminActivitySearchRequest request,
        CancellationToken cancellationToken);

    Task<GarminSourceDocument> GetActivityDetailsAsync(
        string userId,
        string sourceActivityId,
        CancellationToken cancellationToken);

    Task<GarminSourceDocument> GetActivityWorkoutsAsync(
        string userId,
        string sourceActivityId,
        CancellationToken cancellationToken);

    Task<GarminSourceDocument> DownloadActivityAsync(
        string userId,
        string sourceActivityId,
        CancellationToken cancellationToken);

    Task TestConnectionAsync(
        string userId,
        string apiKey,
        CancellationToken cancellationToken);

    Task TestConnectionAsync(string userId, CancellationToken cancellationToken);
}
