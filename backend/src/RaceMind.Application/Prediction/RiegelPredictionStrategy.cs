using RaceMind.Application.Abstractions.Prediction;

namespace RaceMind.Application.Prediction;

public sealed class RiegelPredictionStrategy : IRacePredictionStrategy
{
    private readonly PredictionOptions _options;

    public RiegelPredictionStrategy(PredictionOptions options)
    {
        _options = options;
    }

    public string ModelVersion => "riegel-reference-v1";

    public PredictionCalculation Calculate(
        double sourceDistanceMeters,
        double sourceDurationSeconds,
        double targetDistanceMeters)
    {
        double predictedSeconds = sourceDurationSeconds
            * Math.Pow(targetDistanceMeters / sourceDistanceMeters, _options.Exponent);
        return new PredictionCalculation(
            predictedSeconds,
            predictedSeconds / (targetDistanceMeters / 1000));
    }
}

