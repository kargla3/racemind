using RaceMind.Application.Abstractions.Activities;
using RaceMind.Application.Abstractions.Statistics;
using RaceMind.Application.Activities;

namespace RaceMind.Application.Statistics;

public sealed class StatisticsService : IStatisticsService
{
    private const int DefaultWeekCount = 8;
    private readonly IActivityRepository _activityRepository;
    private readonly TimeProvider _timeProvider;

    public StatisticsService(
        IActivityRepository activityRepository,
        TimeProvider timeProvider)
    {
        _activityRepository = activityRepository;
        _timeProvider = timeProvider;
    }

    public async Task<WeeklyStatisticsResponse> GetWeeklyAsync(
        string userId,
        DateTimeOffset? fromUtc,
        DateTimeOffset? toExclusiveUtc,
        CancellationToken cancellationToken)
    {
        DateTimeOffset currentWeekStart = GetWeekStartUtc(_timeProvider.GetUtcNow());
        DateTimeOffset to = NormalizeToExclusiveWeekStart(toExclusiveUtc ?? currentWeekStart.AddDays(7));
        DateTimeOffset from = GetWeekStartUtc(fromUtc ?? to.AddDays(-7 * DefaultWeekCount));

        if (to <= from)
        {
            throw new ArgumentException("The end of the range must be after its start.", nameof(toExclusiveUtc));
        }

        IReadOnlyList<Activity> activities = await _activityRepository.GetForStatisticsAsync(
            userId,
            from,
            to,
            cancellationToken);
        return new WeeklyStatisticsResponse(from, to, BuildWeeks(from, to, activities));
    }

    public async Task<VolumeChangeResponse> GetVolumeChangeAsync(
        string userId,
        DateTimeOffset? currentWeekStartUtc,
        CancellationToken cancellationToken)
    {
        DateTimeOffset currentStart = GetWeekStartUtc(
            currentWeekStartUtc ?? _timeProvider.GetUtcNow());
        DateTimeOffset previousStart = currentStart.AddDays(-7);
        IReadOnlyList<Activity> activities = await _activityRepository.GetForStatisticsAsync(
            userId,
            previousStart,
            currentStart.AddDays(7),
            cancellationToken);
        IReadOnlyList<WeeklyStatistics> weeks = BuildWeeks(previousStart, currentStart.AddDays(7), activities);
        WeeklyStatistics previousWeek = weeks[0];
        WeeklyStatistics currentWeek = weeks[1];
        double? changePercent = previousWeek.DistanceMeters == 0
            ? null
            : (currentWeek.DistanceMeters - previousWeek.DistanceMeters)
                / previousWeek.DistanceMeters
                * 100;

        return new VolumeChangeResponse(currentWeek, previousWeek, changePercent);
    }

    private static IReadOnlyList<WeeklyStatistics> BuildWeeks(
        DateTimeOffset from,
        DateTimeOffset toExclusive,
        IReadOnlyList<Activity> activities)
    {
        IReadOnlyList<Activity> normalizedActivities = RemoveMultisportDuplicates(activities)
            .Where(activity => IsRunning(activity.Sport?.TypeKey))
            .ToArray();
        List<WeeklyStatistics> result = new();
        for (DateTimeOffset weekStart = from; weekStart < toExclusive; weekStart = weekStart.AddDays(7))
        {
            DateTimeOffset weekEnd = weekStart.AddDays(7);
            List<Activity> weekActivities = normalizedActivities
                .Where(activity => activity.Time?.StartedAtUtc is DateTimeOffset startedAt
                    && startedAt >= weekStart
                    && startedAt < weekEnd)
                .ToList();
            result.Add(CreateWeek(weekStart, weekEnd, weekActivities));
        }

        return result;
    }

    private static IReadOnlyList<Activity> RemoveMultisportDuplicates(IReadOnlyList<Activity> activities)
    {
        Dictionary<string, Activity> parents = activities
            .Where(activity => activity.Relationship?.IsMultisportParent == true)
            .GroupBy(activity => activity.SourceActivityId, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

        HashSet<string> parentIdsWithChildren = activities
            .Where(activity => activity.Relationship?.ParentSourceActivityId is string)
            .Select(activity => activity.Relationship?.ParentSourceActivityId)
            .OfType<string>()
            .ToHashSet(StringComparer.Ordinal);

        return activities
            .Where(activity =>
            {
                string? parentId = activity.Relationship?.ParentSourceActivityId;
                if (parentId is not null
                    && parents.TryGetValue(parentId, out Activity? parent)
                    && HasStatisticsMeasurements(parent))
                {
                    return false;
                }

                return activity.Relationship?.IsMultisportParent != true
                    || !parentIdsWithChildren.Contains(activity.SourceActivityId)
                    || HasStatisticsMeasurements(activity);
            })
            .ToArray();
    }

    private static bool HasStatisticsMeasurements(Activity activity)
        => activity.DistanceMeters is > 0
            || activity.Time?.TimerDurationSeconds is > 0;

    private static bool IsRunning(string? sportTypeKey)
        => !string.IsNullOrWhiteSpace(sportTypeKey)
            && (sportTypeKey.Contains("run", StringComparison.OrdinalIgnoreCase)
                || sportTypeKey.Contains("running", StringComparison.OrdinalIgnoreCase));

    private static WeeklyStatistics CreateWeek(
        DateTimeOffset weekStart,
        DateTimeOffset weekEnd,
        IReadOnlyList<Activity> activities)
    {
        double distanceMeters = activities
            .Where(activity => activity.DistanceMeters is > 0)
            .Sum(activity => activity.DistanceMeters!.Value);
        double totalDurationSeconds = activities
            .Where(activity => activity.Time?.TimerDurationSeconds is > 0)
            .Sum(activity => activity.Time!.TimerDurationSeconds!.Value);
        double timedDistanceMeters = activities
            .Where(activity => activity.DistanceMeters is > 0
                && activity.Time?.TimerDurationSeconds is > 0)
            .Sum(activity => activity.DistanceMeters!.Value);
        double? pace = timedDistanceMeters > 0 && totalDurationSeconds > 0
            ? totalDurationSeconds / (timedDistanceMeters / 1000)
            : null;
        bool hasIncompleteData = activities.Any(activity =>
            activity.DistanceMeters is null or < 0
            || activity.Time?.TimerDurationSeconds is null or < 0);

        return new WeeklyStatistics(
            weekStart,
            weekEnd,
            activities.Count,
            distanceMeters,
            totalDurationSeconds > 0 ? totalDurationSeconds : null,
            pace,
            hasIncompleteData);
    }

    private static DateTimeOffset NormalizeToExclusiveWeekStart(DateTimeOffset value)
    {
        DateTimeOffset weekStart = GetWeekStartUtc(value);
        return value == weekStart ? weekStart : weekStart.AddDays(7);
    }

    private static DateTimeOffset GetWeekStartUtc(DateTimeOffset value)
    {
        DateTimeOffset utc = value.ToUniversalTime();
        int daysFromMonday = ((int)utc.DayOfWeek + 6) % 7;
        return new DateTimeOffset(utc.Date.AddDays(-daysFromMonday), TimeSpan.Zero);
    }
}
