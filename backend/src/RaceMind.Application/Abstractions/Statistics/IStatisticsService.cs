using RaceMind.Application.Statistics;

namespace RaceMind.Application.Abstractions.Statistics;

public interface IStatisticsService
{
    Task<WeeklyStatisticsResponse> GetWeeklyAsync(
        string userId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toExclusiveUtc,
        CancellationToken cancellationToken);

    Task<VolumeChangeResponse> GetVolumeChangeAsync(
        string userId,
        DateTimeOffset? currentWeekStartUtc,
        CancellationToken cancellationToken);
}
