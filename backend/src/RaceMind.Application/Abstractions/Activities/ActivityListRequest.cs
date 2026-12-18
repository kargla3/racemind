namespace RaceMind.Application.Abstractions.Activities;

public sealed record ActivityListRequest(
    DateTimeOffset? FromUtc,
    DateTimeOffset? ToExclusiveUtc,
    int Limit,
    string? Cursor,
    string? SportTypeKey,
    bool RunningOnly = false);
