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

    [Fact]
    public async Task GetHistoryAsync_DoesNotUseActivitiesAfterHistoricalEvaluation()
    {
        DateTimeOffset now = new(2026, 4, 15, 12, 0, 0, TimeSpan.Zero);
        List<PredictionActivityProjection> activities =
        [
            CreateActivity("first", 5000, 1500, new DateTimeOffset(2026, 4, 1, 8, 0, 0, TimeSpan.Zero)),
            CreateActivity("second", 5000, 1200, new DateTimeOffset(2026, 4, 8, 8, 0, 0, TimeSpan.Zero))
        ];
        var reader = new InMemoryPredictionActivityReader(activities);
        var options = new PredictionOptions();
        var service = new RacePredictionService(
            reader,
            new PredictionAggregator(new RiegelPredictionStrategy(options), options),
            new RiegelPredictionStrategy(options),
            options,
            new FixedTimeProvider(now));

        PredictionHistoryResponse result = await service.GetHistoryAsync(
            "user",
            30,
            90,
            [10000],
            CancellationToken.None);

        Assert.Equal(2, result.Points.Count);
        Assert.Equal("first", result.Points[0].AsOfActivityId);
        double firstPrediction = result.Points[0].PredictedDurationSeconds
            ?? throw new InvalidOperationException("The first history point has no prediction.");
        Assert.InRange(firstPrediction, 3127.39, 3127.40);
        Assert.Equal("second", result.Points[1].AsOfActivityId);
        double secondPrediction = result.Points[1].PredictedDurationSeconds
            ?? throw new InvalidOperationException("The second history point has no prediction.");
        Assert.InRange(secondPrediction, 2501.91, 2501.93);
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

    private sealed class InMemoryPredictionActivityReader : IPredictionActivityReader
    {
        private readonly IReadOnlyList<PredictionActivityProjection> _activities;

        public InMemoryPredictionActivityReader(IReadOnlyList<PredictionActivityProjection> activities)
        {
            _activities = activities;
        }

        public Task<PredictionActivityProjection?> GetAsync(
            string userId,
            string activityKey,
            CancellationToken cancellationToken)
            => Task.FromResult(_activities.FirstOrDefault(activity => activity.ActivityKey == activityKey));

        public Task<IReadOnlyList<PredictionActivityProjection>> GetWindowAsync(
            string userId,
            DateTimeOffset fromUtc,
            DateTimeOffset toExclusiveUtc,
            CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<PredictionActivityProjection>>(_activities);
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public FixedTimeProvider(DateTimeOffset utcNow)
        {
            _utcNow = utcNow;
        }

        public override DateTimeOffset GetUtcNow()
            => _utcNow;
    }
}

