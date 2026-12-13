namespace RaceMind.Application.Activities;

public sealed record ActivityWorkout
{
    public required string WorkoutKey { get; init; }

    public string? SourceWorkoutId { get; init; }

    public string? Name { get; init; }

    public IReadOnlyDictionary<string, object?>? Fields { get; init; }
}
