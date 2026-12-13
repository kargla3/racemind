namespace RaceMind.Application.Statistics;

public sealed record WeeklyStatisticsResponse(
    DateTimeOffset FromUtc,
    DateTimeOffset ToExclusiveUtc,
    IReadOnlyList<WeeklyStatistics> Weeks);

public sealed record WeeklyStatistics(
    DateTimeOffset WeekStartUtc,
    DateTimeOffset WeekEndUtc,
    int ActivityCount,
    double DistanceMeters,
    double? TotalDurationSeconds,
    double? WeightedAveragePaceSecondsPerKilometer,
    bool HasIncompleteData);
