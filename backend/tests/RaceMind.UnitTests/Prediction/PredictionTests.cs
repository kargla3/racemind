using RaceMind.Application.Abstractions.Prediction;
using RaceMind.Application.Prediction;
using Xunit;

namespace RaceMind.UnitTests.Prediction;

public sealed class PredictionTests
{
    [Fact]
    public void Calculate_5000MetersIn1500Seconds_ReturnsRiegelEquivalent()
    {
        var strategy = new RiegelPredictionStrategy(new PredictionOptions());

        PredictionCalculation result = strategy.Calculate(5000, 1500, 10000);

        Assert.Equal(3127.397, result.PredictedDurationSeconds, 2);
        Assert.Equal(312.7397, result.PredictedPaceSecondsPerKilometer, 2);
    }

    [Fact]
    public void Aggregate_UsesOnlyCandidatesWithinFivePercentAndReturnsWeightedMean()
    {
        var options = new PredictionOptions();
        var aggregator = new PredictionAggregator(new RiegelPredictionStrategy(options), options);
        DateTimeOffset asOf = new(2026, 4, 1, 0, 0, 0, TimeSpan.Zero);
        PredictionActivityProjection first = CreateActivity("one", 5000, 1500, asOf.AddDays(-1));
        PredictionActivityProjection second = CreateActivity("two", 5000, 1570, asOf.AddDays(-2));
        PredictionActivityProjection slow = CreateActivity("slow", 5000, 1800, asOf.AddDays(-1));

        PredictionTargetResult result = aggregator.Aggregate(5000, [first, second, slow], asOf);

        Assert.Equal(2, result.ReferenceCount);
        Assert.Equal(1500, result.CandidateRangeMinimumSeconds);
        Assert.Equal(1570, result.CandidateRangeMaximumSeconds);
        Assert.Equal(2, result.Sources.Count);
        Assert.Equal(1, result.Sources.Sum(source => source.NormalizedWeight), 10);
    }

    [Fact]
    public void Aggregate_OneSource_ReturnsSingleSourceWarning()
    {
        var options = new PredictionOptions();
        var aggregator = new PredictionAggregator(new RiegelPredictionStrategy(options), options);
        DateTimeOffset asOf = new(2026, 4, 1, 0, 0, 0, TimeSpan.Zero);

        PredictionTargetResult result = aggregator.Aggregate(
            42195,
            [CreateActivity("one", 5000, 1500, asOf.AddDays(-1))],
            asOf);

        Assert.Contains(result.Warnings, warning => warning.Code == "singleSource");
        Assert.Contains(result.Warnings, warning => warning.Code == "marathonEnduranceNotValidated");
    }

    private static PredictionActivityProjection CreateActivity(
        string key,
        double distance,
        double duration,
        DateTimeOffset endedAt)
        => new(
            key,
            key,
            endedAt.AddMinutes(-25),
            endedAt,
            distance,
            duration,
            "running",
            "training",
            false,
            null,
            false);
}

