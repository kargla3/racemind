namespace RaceMind.Application.Activities;

public sealed record ActivityPerformance
{
    public IReadOnlyDictionary<string, double>? BestSplitSecondsByDistanceMeters { get; init; }
}

public sealed record ActivityDevice(
    string? Manufacturer,
    long? LapCount);
