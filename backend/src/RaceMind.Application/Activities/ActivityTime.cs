namespace RaceMind.Application.Activities;

public sealed record ActivityTime
{
    public DateTimeOffset? StartedAtUtc { get; init; }

    public DateTimeOffset? EndedAtUtc { get; init; }

    public string? StartLocalText { get; init; }

    public string? LocalDate { get; init; }

    public string? TimeZoneId { get; init; }

    public long? UtcOffsetSeconds { get; init; }

    public double? TimerDurationSeconds { get; init; }

    public double? ElapsedDurationSeconds { get; init; }

    public double? MovingDurationSeconds { get; init; }
}
