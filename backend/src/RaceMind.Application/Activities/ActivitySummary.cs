namespace RaceMind.Application.Activities;

public sealed record ActivitySummary(
    string ActivityKey,
    string SourceActivityId,
    string? Name,
    DateTimeOffset? StartedAtUtc,
    double? DistanceMeters,
    double? TimerDurationSeconds,
    double? AverageHeartRateBpm,
    string? SportTypeKey,
    double? ElapsedDurationSeconds = null);
