namespace RaceMind.Application.Abstractions.Prediction;

public interface IRacePredictionService
{
    Task<PredictionResponse?> GetActivityPredictionAsync(
        string userId,
        string activityKey,
        IReadOnlyList<double>? targetDistancesMeters,
        CancellationToken cancellationToken);

    Task<PredictionResponse> GetOverviewAsync(
        string userId,
        int windowDays,
        string? asOfActivityKey,
        IReadOnlyList<double>? targetDistancesMeters,
        CancellationToken cancellationToken);

}

