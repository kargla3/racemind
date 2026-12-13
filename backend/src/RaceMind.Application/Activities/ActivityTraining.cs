namespace RaceMind.Application.Activities;

public sealed record ActivityPower
{
    public double? AverageWatts { get; init; }

    public double? MinWatts { get; init; }

    public double? MaxWatts { get; init; }

    public double? NormalizedWatts { get; init; }

    public double? Best20MinuteAverageWatts { get; init; }

    public double? ThresholdWatts { get; init; }

    public IReadOnlyDictionary<string, double>? ZoneDurationsSeconds { get; init; }

    public IReadOnlyDictionary<string, double>? BestAverageWattsByWindowSeconds { get; init; }
}

public sealed record ActivityTraining
{
    public double? AerobicEffect { get; init; }

    public double? AnaerobicEffect { get; init; }

    public string? EffectLabel { get; init; }

    public string? AerobicEffectMessage { get; init; }

    public string? AnaerobicEffectMessage { get; init; }

    public double? Load { get; init; }

    public double? StressScore { get; init; }

    public double? IntensityFactorSourceValue { get; init; }

    public string? IntensityFactorSourceKind { get; init; }

    public double? ImpactLoadEquivalentMeters { get; init; }
}

public sealed record ActivityFitness
{
    public double? Vo2MaxSourceValue { get; init; }

    public double? LactateThresholdHeartRateBpm { get; init; }

    public double? LactateThresholdSpeedMetersPerSecond { get; init; }
}

public sealed record ActivityStamina
{
    public double? StartPotential { get; init; }

    public double? EndPotential { get; init; }

    public double? MinimumAvailable { get; init; }
}
