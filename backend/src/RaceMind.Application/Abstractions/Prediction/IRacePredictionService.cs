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

    Task<PredictionHistoryResponse> GetHistoryAsync(
        string userId,
        int historyDays,
        int windowDays,
        IReadOnlyList<double>? targetDistancesMeters,
        CancellationToken cancellationToken);

}

