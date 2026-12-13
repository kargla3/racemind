namespace RaceMind.Application.Abstractions.Garmin;

public interface IGarminTokenProvider
{
    Task<string> GetAccessTokenAsync(string userId, CancellationToken cancellationToken);
}
