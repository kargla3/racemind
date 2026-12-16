using RaceMind.Application.Abstractions.Prediction;

namespace RaceMind.Application.Prediction;

public sealed class PredictionAggregator : IPredictionAggregator
{
    private static readonly double[] s_standardDistances = [5000, 10000, 21097.5, 42195];
    private readonly IRacePredictionStrategy _strategy;
    private readonly PredictionOptions _options;

    public PredictionAggregator(IRacePredictionStrategy strategy, PredictionOptions options)
    {
        _strategy = strategy;
        _options = options;
    }

    public PredictionTargetResult Aggregate(
        double targetDistanceMeters,
        IReadOnlyList<PredictionActivityProjection> references,
        DateTimeOffset asOfUtc)
    {
        List<Candidate> candidates = references
            .Select(activity => CreateCandidate(activity, targetDistanceMeters, asOfUtc))
            .OrderBy(candidate => candidate.Calculation.PredictedDurationSeconds)
            .ThenByDescending(candidate => candidate.Activity.EndedAtUtc)
            .ThenBy(candidate => candidate.Activity.ActivityKey, StringComparer.Ordinal)
            .ToList();
        double bestSeconds = candidates[0].Calculation.PredictedDurationSeconds;
        List<Candidate> selected = candidates
            .Where(candidate => candidate.Calculation.PredictedDurationSeconds <= bestSeconds * 1.05)
            .Take(3)
            .ToList();
        double totalWeight = selected.Sum(candidate => candidate.Weight);
        double predictedSeconds = selected.Sum(candidate =>
            candidate.Calculation.PredictedDurationSeconds * candidate.Weight) / totalWeight;
        IReadOnlyList<PredictionSourceResult> sources = selected
            .Select(candidate => new PredictionSourceResult(
                candidate.Activity.ActivityKey,
                candidate.Calculation.PredictedDurationSeconds,
                candidate.Weight / totalWeight))
            .ToArray();
        List<PredictionWarning> warnings = new();
        if (selected.Count == 1)
        {
            warnings.Add(new PredictionWarning("singleSource", "Only one source activity was selected."));
        }

        if (targetDistanceMeters == 42195)
        {
            warnings.Add(new PredictionWarning(
                "marathonEnduranceNotValidated",
                "The model does not validate marathon endurance."));
        }

        if (!s_standardDistances.Contains(targetDistanceMeters))
        {
            warnings.Add(new PredictionWarning(
                "distanceExtrapolation",
                "The target is outside the standard race distances."));
        }

        return new PredictionTargetResult(
            targetDistanceMeters,
            "computed",
            predictedSeconds,
            FormatDuration(predictedSeconds),
            predictedSeconds / (targetDistanceMeters / 1000),
            selected.Count,
            selected.Max(candidate => candidate.Activity.EndedAtUtc),
            selected.Select(candidate => candidate.Activity.ActivityKey).ToArray(),
            selected.Min(candidate => candidate.Calculation.PredictedDurationSeconds),
            selected.Max(candidate => candidate.Calculation.PredictedDurationSeconds),
            sources,
            warnings);
    }

    private Candidate CreateCandidate(
        PredictionActivityProjection activity,
        double targetDistanceMeters,
        DateTimeOffset asOfUtc)
    {
        PredictionCalculation calculation = _strategy.Calculate(
            activity.DistanceMeters!.Value,
            activity.ElapsedDurationSeconds!.Value,
            targetDistanceMeters);
        double ageDays = Math.Max(0, (asOfUtc - activity.EndedAtUtc!.Value).TotalDays);
        double recencyWeight = Math.Pow(2, -ageDays / _options.HalfLifeDays);
        double distanceWeight = Math.Exp(-Math.Abs(Math.Log(
            targetDistanceMeters / activity.DistanceMeters.Value)));
        return new Candidate(activity, calculation, recencyWeight * distanceWeight);
    }

    private static string FormatDuration(double seconds)
    {
        TimeSpan value = TimeSpan.FromSeconds(Math.Round(seconds, MidpointRounding.AwayFromZero));
        int hours = (int)value.TotalHours;
        return $"{hours:00}:{value.Minutes:00}:{value.Seconds:00}";
    }

    private sealed record Candidate(
        PredictionActivityProjection Activity,
        PredictionCalculation Calculation,
        double Weight);
}

