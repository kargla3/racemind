namespace RaceMind.Application.Abstractions.Prediction;

public interface IRacePredictionStrategy
{
    string ModelVersion { get; }

    PredictionCalculation Calculate(
        double sourceDistanceMeters,
        double sourceDurationSeconds,
        double targetDistanceMeters);
}

