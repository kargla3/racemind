namespace RaceMind.Application.Statistics;

public sealed record VolumeChangeResponse(
    WeeklyStatistics CurrentWeek,
    WeeklyStatistics PreviousWeek,
    double? DistanceChangePercent);
