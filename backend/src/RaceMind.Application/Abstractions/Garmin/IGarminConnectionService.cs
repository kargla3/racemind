namespace RaceMind.Application.Abstractions.Garmin;

public interface IGarminConnectionService
{
    Task<GarminConnectionStatus> GetStatusAsync(string userId, CancellationToken cancellationToken);

    Task<GarminConnectionStatus> SaveApiKeyAsync(
        string userId,
        string apiKey,
        CancellationToken cancellationToken);

    Task DeleteAsync(string userId, CancellationToken cancellationToken);
}
