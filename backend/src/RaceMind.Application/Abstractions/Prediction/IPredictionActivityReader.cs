namespace RaceMind.Application.Abstractions.Prediction;

public interface IPredictionActivityReader
{
    Task<PredictionActivityProjection?> GetAsync(
        string userId,
        string activityKey,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<PredictionActivityProjection>> GetWindowAsync(
        string userId,
        DateTimeOffset fromUtc,
        DateTimeOffset toExclusiveUtc,
        CancellationToken cancellationToken);
}

