namespace RaceMind.Application.Activities;

public sealed record ActivitySplitSummary
{
    public required string SplitKey { get; init; }

    public string? SplitType { get; init; }

    public long? Index { get; init; }

    public long? RepresentedPartCount { get; init; }

    public IReadOnlyDictionary<string, double?>? Metrics { get; init; }
}
