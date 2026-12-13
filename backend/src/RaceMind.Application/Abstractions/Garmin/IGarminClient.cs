namespace RaceMind.Application.Abstractions.Garmin;

public interface IGarminClient
{
    Task TestConnectionAsync(
        string userId,
        string apiKey,
        CancellationToken cancellationToken);

    Task TestConnectionAsync(string userId, CancellationToken cancellationToken);
}
