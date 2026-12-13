namespace RaceMind.Application.Activities;

public sealed record ActivitySpeed(
    double? AverageMetersPerSecond,
    double? AverageMovingMetersPerSecond,
    double? MaxMetersPerSecond,
    double? GradeAdjustedAverageMetersPerSecond);

public sealed record ActivityElevation(
    double? GainMeters,
    double? LossMeters,
    double? MinMeters,
    double? MaxMeters,
    double? AverageMeters);

public sealed record ActivityLocation(
    string? Name,
    ActivityGeoPoint? Start,
    ActivityGeoPoint? End);

public sealed record ActivityGeoPoint(double Latitude, double Longitude);

public sealed record ActivityEnvironment(
    double? MinTemperatureCelsius,
    double? MaxTemperatureCelsius,
    double? AverageTemperatureCelsius,
    double? UnpavedPercent);
