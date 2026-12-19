using System.Globalization;
using RaceMind.Application.Abstractions.Prediction;

namespace RaceMind.Application.Prediction;

public sealed class RacePredictionService : IRacePredictionService
{
    private static readonly double[] s_defaultTargets = [5000, 10000, 21097.5, 42195];
    private readonly IPredictionActivityReader _activityReader;
    private readonly IPredictionAggregator _aggregator;
    private readonly IRacePredictionStrategy _strategy;
    private readonly PredictionOptions _options;
    private readonly TimeProvider _timeProvider;

    public RacePredictionService(
        IPredictionActivityReader activityReader,
        IPredictionAggregator aggregator,
        IRacePredictionStrategy strategy,
        PredictionOptions options,
        TimeProvider timeProvider)
    {
        _activityReader = activityReader;
        _aggregator = aggregator;
        _strategy = strategy;
        _options = options;
        _timeProvider = timeProvider;
    }

    public async Task<PredictionResponse?> GetActivityPredictionAsync(
        string userId,
        string activityKey,
        IReadOnlyList<double>? targetDistancesMeters,
        CancellationToken cancellationToken)
    {
        PredictionActivityProjection? activity = await _activityReader.GetAsync(
            userId,
            activityKey,
            cancellationToken);
        if (activity is null)
        {
            return null;
        }

        DateTimeOffset calculatedAt = _timeProvider.GetUtcNow();
        IReadOnlyList<double> targets = ValidateTargets(targetDistancesMeters, _options.MaximumTargets);
        if (!TryValidate(activity, calculatedAt, out string? rejectionCode, out string? rejectionMessage))
        {
            throw new InvalidOperationException($"{rejectionCode}: {rejectionMessage}");
        }

        List<PredictionWarning> sourceWarnings = new();
        if (activity.EndedAtUtc < calculatedAt.AddDays(-_options.DefaultWindowDays))
        {
            sourceWarnings.Add(new PredictionWarning(
                "staleReference",
                "The selected activity is outside the default form window."));
        }

        IReadOnlyList<PredictionTargetResult> results = targets
            .Select(target => CreateSingleResult(activity, target, sourceWarnings))
            .ToArray();
        return new PredictionResponse(
            "activity",
            "computed",
            "effortEquivalent",
            _strategy.ModelVersion,
            "prediction-config-v2",
            calculatedAt,
            calculatedAt,
            null,
            null,
            activityKey,
            null,
            1,
            1,
            new Dictionary<string, int>(),
            results,
            activity.DistanceMeters,
            activity.ElapsedDurationSeconds);
    }

    public async Task<PredictionResponse> GetOverviewAsync(
        string userId,
        int windowDays,
        string? asOfActivityKey,
        IReadOnlyList<double>? targetDistancesMeters,
        CancellationToken cancellationToken)
    {
        if (windowDays is < 1 or > 365)
        {
            throw new ArgumentOutOfRangeException(nameof(windowDays));
        }

        DateTimeOffset calculatedAt = _timeProvider.GetUtcNow();
        string? resolvedAsOfActivityKey = asOfActivityKey;
        DateTimeOffset asOfUtc = calculatedAt;
        IReadOnlyList<PredictionActivityProjection>? allActivities = null;
        if (asOfActivityKey is not null)
        {
            PredictionActivityProjection? asOfActivity = await _activityReader.GetAsync(
                userId,
                asOfActivityKey,
                cancellationToken);
            if (asOfActivity?.EndedAtUtc is not DateTimeOffset endedAt)
            {
                if (asOfActivity is null)
                {
                    throw new KeyNotFoundException("The as-of activity was not found.");
                }

                throw new InvalidOperationException("The as-of activity has no valid end time.");
            }

            asOfUtc = endedAt;
        }
        else
        {
            allActivities = await _activityReader.GetWindowAsync(
                userId,
                DateTimeOffset.UnixEpoch,
                calculatedAt.AddTicks(1),
                cancellationToken);
            PredictionActivityProjection? latestRun = allActivities
                .Where(activity => IsRunning(activity.SportTypeKey))
                .Where(activity => activity.EndedAtUtc is not null && activity.EndedAtUtc <= calculatedAt)
                .OrderByDescending(activity => activity.EndedAtUtc)
                .ThenByDescending(activity => activity.ActivityKey, StringComparer.Ordinal)
                .FirstOrDefault();
            if (latestRun?.EndedAtUtc is not DateTimeOffset latestEnd)
            {
                return CreateInsufficientOverviewResponse(calculatedAt, windowDays, targets: ValidateTargets(targetDistancesMeters, _options.MaximumTargets));
            }

            asOfUtc = latestEnd;
            resolvedAsOfActivityKey = latestRun.ActivityKey;
        }

        DateTimeOffset windowFromUtc = asOfUtc.AddDays(-windowDays);
        IReadOnlyList<PredictionActivityProjection> activities = allActivities is not null
            ? allActivities
                .Where(activity => activity.StartedAtUtc >= windowFromUtc && activity.StartedAtUtc <= asOfUtc)
                .ToArray()
            : await _activityReader.GetWindowAsync(
                userId,
                windowFromUtc,
                asOfUtc.AddTicks(1),
                cancellationToken);
        Dictionary<string, int> rejections = new(StringComparer.Ordinal);
        List<PredictionActivityProjection> references = SelectReferences(activities, asOfUtc, rejections);
        IReadOnlyList<double> targets = ValidateTargets(targetDistancesMeters, _options.MaximumTargets);
        List<PredictionTargetResult> results = references.Count == 0
            ? targets.Select(CreateInsufficientResult).ToList()
            : targets.Select(target => _aggregator.Aggregate(target, references, asOfUtc)).ToList();
        return new PredictionResponse(
            "overview",
            references.Count == 0 ? "insufficientData" : "computed",
            "overview",
            "riegel-overview-v1",
            "prediction-config-v2",
            calculatedAt,
            asOfUtc,
            windowFromUtc,
            windowDays,
            null,
            resolvedAsOfActivityKey,
            activities.Count,
            references.Count,
            rejections,
            results);
    }

    public async Task<PredictionHistoryResponse> GetHistoryAsync(
        string userId,
        int historyDays,
        int windowDays,
        IReadOnlyList<double>? targetDistancesMeters,
        CancellationToken cancellationToken)
    {
        if (historyDays is < 1 or > 730)
        {
            throw new ArgumentOutOfRangeException(nameof(historyDays));
        }

        if (windowDays is < 1 or > 365)
        {
            throw new ArgumentOutOfRangeException(nameof(windowDays));
        }

        DateTimeOffset calculatedAt = _timeProvider.GetUtcNow();
        DateTimeOffset fromUtc = calculatedAt.AddDays(-historyDays);
        IReadOnlyList<double> targets = ValidateTargets(targetDistancesMeters, _options.MaximumTargets);
        IReadOnlyList<PredictionActivityProjection> activities = await _activityReader.GetWindowAsync(
            userId,
            fromUtc.AddDays(-windowDays),
            calculatedAt.AddTicks(1),
            cancellationToken);

        List<PredictionActivityProjection> weeklyReferences = activities
            .Where(activity => IsRunning(activity.SportTypeKey))
            .Where(activity => activity.EndedAtUtc is DateTimeOffset endedAt
                && endedAt >= fromUtc
                && endedAt <= calculatedAt)
            .GroupBy(activity => activity.EndedAtUtc is DateTimeOffset endedAt
                ? GetIsoWeekKey(endedAt)
                : string.Empty)
            .Select(group => group
                .OrderByDescending(activity => activity.EndedAtUtc)
                .ThenByDescending(activity => activity.ActivityKey, StringComparer.Ordinal)
                .First())
            .OrderBy(activity => activity.EndedAtUtc)
            .ThenBy(activity => activity.ActivityKey, StringComparer.Ordinal)
            .ToList();

        List<PredictionHistoryPoint> points = new();
        foreach (PredictionActivityProjection reference in weeklyReferences)
        {
            if (reference.EndedAtUtc is not DateTimeOffset asOfUtc)
            {
                continue;
            }
            IReadOnlyList<PredictionActivityProjection> windowActivities = activities
                .Where(activity => activity.StartedAtUtc >= asOfUtc.AddDays(-windowDays)
                    && activity.StartedAtUtc <= asOfUtc)
                .ToArray();
            Dictionary<string, int> rejections = new(StringComparer.Ordinal);
            List<PredictionActivityProjection> references = SelectReferences(
                windowActivities,
                asOfUtc,
                rejections);

            foreach (double target in targets)
            {
                PredictionTargetResult result = references.Count == 0
                    ? CreateInsufficientResult(target)
                    : _aggregator.Aggregate(target, references, asOfUtc);
                points.Add(new PredictionHistoryPoint(
                    asOfUtc,
                    reference.ActivityKey,
                    target,
                    result.Status,
                    result.PredictedDurationSeconds,
                    result.PredictedTimeFormatted,
                    result.PredictedPaceSecondsPerKilometer,
                    result.ReferenceCount,
                    result.Warnings));
            }
        }

        return new PredictionHistoryResponse(
            "history",
            points.Any(point => point.Status == "computed") ? "computed" : "insufficientData",
            historyDays,
            windowDays,
            fromUtc,
            calculatedAt,
            points);
    }

    private PredictionResponse CreateInsufficientOverviewResponse(
        DateTimeOffset calculatedAt,
        int windowDays,
        IReadOnlyList<double> targets)
    {
        DateTimeOffset windowFrom = calculatedAt.AddDays(-windowDays);
        return new PredictionResponse(
            "overview",
            "insufficientData",
            "overview",
            "riegel-overview-v1",
            "prediction-config-v2",
            calculatedAt,
            calculatedAt,
            windowFrom,
            windowDays,
            null,
            null,
            0,
            0,
            new Dictionary<string, int> { ["noCompletedRunningActivity"] = 1 },
            targets.Select(CreateInsufficientResult).ToArray());
    }

    private List<PredictionActivityProjection> SelectReferences(
        IReadOnlyList<PredictionActivityProjection> activities,
        DateTimeOffset asOfUtc,
        IDictionary<string, int> rejections)
    {
        List<PredictionActivityProjection> valid = new();
        foreach (PredictionActivityProjection activity in activities)
        {
            if (!TryValidate(activity, asOfUtc, out string? code, out _))
            {
                Increment(rejections, code!);
                continue;
            }

            valid.Add(activity);
        }

        HashSet<string> sourceIds = valid.Select(activity => activity.SourceActivityId).ToHashSet();
        return valid
            .Where(activity => activity.ParentSourceActivityId is null
                || !sourceIds.Contains(activity.ParentSourceActivityId))
            .GroupBy(activity => activity.SourceActivityId, StringComparer.Ordinal)
            .Select(group => group.OrderBy(activity => activity.ActivityKey, StringComparer.Ordinal).First())
            .ToList();
    }

    private PredictionTargetResult CreateSingleResult(
        PredictionActivityProjection activity,
        double target,
        IReadOnlyList<PredictionWarning> sourceWarnings)
    {
        PredictionCalculation calculation = _strategy.Calculate(
            activity.DistanceMeters!.Value,
            activity.ElapsedDurationSeconds!.Value,
            target);
        List<PredictionWarning> warnings = sourceWarnings.ToList();
        if (target == 42195)
        {
            warnings.Add(new PredictionWarning(
                "marathonEnduranceNotValidated",
                "The model does not validate marathon endurance."));
        }

        if (!s_defaultTargets.Contains(target))
        {
            warnings.Add(new PredictionWarning(
                "distanceExtrapolation",
                "The target is outside the standard race distances."));
        }

        return new PredictionTargetResult(
            target,
            "computed",
            calculation.PredictedDurationSeconds,
            FormatDuration(calculation.PredictedDurationSeconds),
            calculation.PredictedPaceSecondsPerKilometer,
            1,
            activity.EndedAtUtc,
            [activity.ActivityKey],
            null,
            null,
            [],
            warnings);
    }

    private static PredictionTargetResult CreateInsufficientResult(double target)
        => new(target, "insufficientData", null, null, null, 0, null, [], null, null, [], []);

    private static bool TryValidate(
        PredictionActivityProjection activity,
        DateTimeOffset asOfUtc,
        out string? rejectionCode,
        out string? rejectionMessage)
    {
        rejectionCode = null;
        rejectionMessage = null;
        if (activity.StartedAtUtc is not DateTimeOffset startedAt
            || activity.EndedAtUtc is not DateTimeOffset endedAt)
        {
            rejectionCode = "incompleteActivity";
            rejectionMessage = "The activity has no complete start and end time.";
        }
        else if (endedAt > asOfUtc)
        {
            rejectionCode = "futureActivity";
            rejectionMessage = "The activity ends after the evaluation moment.";
        }
        else if (!IsRunning(activity.SportTypeKey))
        {
            rejectionCode = "unsupportedSport";
            rejectionMessage = "The activity is not a running activity.";
        }
        else if (activity.DistanceMeters is not double distance
            || !double.IsFinite(distance)
            || distance is < 1000 or > 42195)
        {
            rejectionCode = "invalidDistance";
            rejectionMessage = "The activity distance is outside the supported range.";
        }
        else if (activity.ElapsedDurationSeconds is not double duration
            || !double.IsFinite(duration)
            || duration <= 0)
        {
            rejectionCode = "missingElapsedDuration";
            rejectionMessage = "The activity has no valid elapsed duration.";
        }

        return rejectionCode is null;
    }

    private static bool IsRunning(string? sportTypeKey)
        => !string.IsNullOrWhiteSpace(sportTypeKey)
            && (sportTypeKey.Contains("run", StringComparison.OrdinalIgnoreCase)
                || sportTypeKey.Contains("running", StringComparison.OrdinalIgnoreCase));

    private static string GetIsoWeekKey(DateTimeOffset value)
    {
        DateTime utcDate = value.UtcDateTime.Date;
        return $"{ISOWeek.GetYear(utcDate):0000}-{ISOWeek.GetWeekOfYear(utcDate):00}";
    }

    private static IReadOnlyList<double> ValidateTargets(IReadOnlyList<double>? targets, int maximumTargets)
    {
        if (targets is not null && targets.Count == 0)
        {
            throw new ArgumentException("At least one target distance is required.");
        }

        IEnumerable<double> values = targets is null
            ? s_defaultTargets
            : targets;
        double[] distinct = values.Distinct().OrderBy(value => value).ToArray();
        if (distinct.Length > maximumTargets
            || distinct.Any(value => !double.IsFinite(value) || value is < 1000 or > 42195))
        {
            throw new ArgumentException("Target distances must be finite, unique, and between 1000 and 42195 meters.");
        }

        return distinct;
    }

    private static string FormatDuration(double seconds)
    {
        TimeSpan duration = TimeSpan.FromSeconds(Math.Round(seconds, MidpointRounding.AwayFromZero));
        int hours = (int)duration.TotalHours;
        return $"{hours:00}:{duration.Minutes:00}:{duration.Seconds:00}";
    }

    private static void Increment(IDictionary<string, int> values, string key)
        => values[key] = values.TryGetValue(key, out int count) ? count + 1 : 1;
}

