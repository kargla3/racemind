namespace RaceMind.Application.Activities;

public sealed record Activity
{
    public required string SchemaVersion { get; init; }

    public required string Provider { get; init; }

    public required string SourceActivityId { get; init; }

    public string? SourceActivityUuid { get; init; }

    public string? SourceUserId { get; init; }

    public string? Name { get; init; }

    public string? Description { get; init; }

    public ActivitySport? Sport { get; init; }

    public ActivityEvent? Event { get; init; }

    public ActivityRelationship? Relationship { get; init; }

    public ActivityFlags? Flags { get; init; }

    public ActivityTime? Time { get; init; }

    public double? DistanceMeters { get; init; }

    public ActivitySpeed? Speed { get; init; }

    public ActivityElevation? Elevation { get; init; }

    public ActivityLocation? Location { get; init; }

    public ActivityEnvironment? Environment { get; init; }

    public ActivitySurface? Surface { get; init; }

    public ActivityHeartRate? HeartRate { get; init; }

    public ActivityRunning? Running { get; init; }

    public ActivityPower? Power { get; init; }

    public ActivityTraining? Training { get; init; }

    public ActivityFitness? Fitness { get; init; }

    public ActivityStamina? Stamina { get; init; }

    public ActivityEnergy? Energy { get; init; }

    public ActivityHydration? Hydration { get; init; }

    public ActivityRespiration? Respiration { get; init; }

    public ActivityStress? Stress { get; init; }

    public ActivityBodyBattery? BodyBattery { get; init; }

    public ActivityFeedback? Feedback { get; init; }

    public ActivityIntensity? Intensity { get; init; }

    public ActivityPerformance? Performance { get; init; }

    public ActivityDevice? Device { get; init; }

    public ActivityImportMetadata? Import { get; init; }
}
