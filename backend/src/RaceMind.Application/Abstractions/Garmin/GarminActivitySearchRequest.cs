namespace RaceMind.Application.Abstractions.Garmin;

public sealed record GarminActivitySearchRequest
{
    public int Start { get; init; }

    public int Limit { get; init; } = 20;

    public string? StartDate { get; init; }

    public string? EndDate { get; init; }

    public string? ActivityType { get; init; }

    public string? ActivitySubType { get; init; }
}
