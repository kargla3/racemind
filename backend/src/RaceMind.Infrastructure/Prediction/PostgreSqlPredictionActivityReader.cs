using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RaceMind.Application.Abstractions.Prediction;
using RaceMind.Application.Activities;
using RaceMind.Infrastructure.Authentication;

namespace RaceMind.Infrastructure.Prediction;

public sealed class PostgreSqlPredictionActivityReader : IPredictionActivityReader
{
    private readonly ApplicationDbContext _dbContext;

    public PostgreSqlPredictionActivityReader(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PredictionActivityProjection?> GetAsync(
        string userId,
        string activityKey,
        CancellationToken cancellationToken)
    {
        Guid ownerId = ParseUserId(userId);
        var row = await _dbContext.Activities
            .AsNoTracking()
            .Where(activity => activity.UserId == ownerId && activity.ActivityKey == activityKey)
            .Select(activity => new
            {
                activity.ActivityKey,
                activity.SourceActivityId,
                activity.PayloadJson
            })
            .SingleOrDefaultAsync(cancellationToken);
        return row is null ? null : Map(row.ActivityKey, row.SourceActivityId, row.PayloadJson);
    }

    public async Task<IReadOnlyList<PredictionActivityProjection>> GetWindowAsync(
        string userId,
        DateTimeOffset fromUtc,
        DateTimeOffset toExclusiveUtc,
        CancellationToken cancellationToken)
    {
        Guid ownerId = ParseUserId(userId);
        var rows = await _dbContext.Activities
            .AsNoTracking()
            .Where(activity => activity.UserId == ownerId
                && activity.StartedAtUtc >= fromUtc
                && activity.StartedAtUtc < toExclusiveUtc)
            .Select(activity => new
            {
                activity.ActivityKey,
                activity.SourceActivityId,
                activity.PayloadJson
            })
            .ToListAsync(cancellationToken);
        return rows
            .Select(row => Map(row.ActivityKey, row.SourceActivityId, row.PayloadJson))
            .ToArray();
    }

    private static PredictionActivityProjection Map(
        string activityKey,
        string sourceActivityId,
        string payloadJson)
    {
        Activity activity = JsonSerializer.Deserialize<Activity>(payloadJson)
            ?? throw new InvalidOperationException("The stored activity payload is invalid.");
        DateTimeOffset? endedAtUtc = activity.Time?.EndedAtUtc;
        if (endedAtUtc is null
            && activity.Time?.StartedAtUtc is DateTimeOffset startedAtUtc
            && activity.Time.ElapsedDurationSeconds is > 0 and double elapsedDurationSeconds)
        {
            endedAtUtc = startedAtUtc.AddSeconds(elapsedDurationSeconds);
        }

        return new PredictionActivityProjection(
            activityKey,
            sourceActivityId,
            activity.Time?.StartedAtUtc,
            endedAtUtc,
            activity.DistanceMeters,
            activity.Time?.ElapsedDurationSeconds,
            activity.Sport?.TypeKey,
            activity.Event?.TypeKey,
            activity.Flags?.IsManual,
            activity.Relationship?.ParentSourceActivityId,
            activity.Relationship?.IsMultisportParent);
    }

    private static Guid ParseUserId(string userId)
        => Guid.TryParse(userId, out Guid parsedUserId)
            ? parsedUserId
            : throw new ArgumentException("The user identifier is invalid.", nameof(userId));
}

