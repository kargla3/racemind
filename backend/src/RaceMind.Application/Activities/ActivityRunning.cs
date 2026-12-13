namespace RaceMind.Application.Activities;

public sealed record ActivityHeartRate
{
    public double? AverageBpm { get; init; }

    public double? MinBpm { get; init; }

    public double? MaxBpm { get; init; }

    public double? RecoveryBpm { get; init; }

    public IReadOnlyDictionary<string, double>? ZoneDurationsSeconds { get; init; }
}

public sealed record ActivityRunning
{
    public double? AverageCadenceStepsPerMinute { get; init; }

    public double? MaxCadenceStepsPerMinute { get; init; }

    public long? Steps { get; init; }

    public double? AverageStrideLengthMeters { get; init; }

    public double? AverageGroundContactMilliseconds { get; init; }

    public double? AverageVerticalOscillationMeters { get; init; }

    public double? StepSpeedLossMeters { get; init; }

    public double? StepSpeedLossPercent { get; init; }

    public double? VerticalRatioSourceValue { get; init; }

    public double? GroundContactBalanceSourceValue { get; init; }
}
