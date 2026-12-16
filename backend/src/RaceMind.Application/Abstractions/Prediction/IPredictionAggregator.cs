namespace RaceMind.Application.Abstractions.Prediction;

public interface IPredictionAggregator
{
    PredictionTargetResult Aggregate(
        double targetDistanceMeters,
        IReadOnlyList<PredictionActivityProjection> references,
        DateTimeOffset asOfUtc);
}

