namespace RaceMind.Application.Activities;

public sealed record ActivityEnergy(
    double? CaloriesKilocalories,
    double? BasalCaloriesKilocalories);

public sealed record ActivityHydration(
    double? EstimatedLossMilliliters,
    double? ConsumedMilliliters);

public sealed record ActivityRespiration(
    double? AveragePerMinute,
    double? MinPerMinute,
    double? MaxPerMinute);

public sealed record ActivityStress(
    double? Start,
    double? End,
    double? Average,
    double? Max,
    double? Change);

public sealed record ActivityBodyBattery(double? Change);

public sealed record ActivityFeedback
{
    public double? PerceivedEffort { get; init; }

    public double? DirectRpe { get; init; }

    public string? Feeling { get; init; }

    public double? ComplianceScore { get; init; }
}

public sealed record ActivityIntensity(
    double? ModerateMinutes,
    double? VigorousMinutes);
