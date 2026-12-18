using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RaceMind.Application.Abstractions.Activities;
using RaceMind.Application.Activities;
using RaceMind.Infrastructure.Authentication;
using RaceMind.Infrastructure.Persistence;

namespace RaceMind.Infrastructure.Activities;

public sealed class PostgreSqlActivityRepository : IActivityRepository
{
    private const int CursorVersion = 1;
    private readonly ApplicationDbContext _dbContext;

    public PostgreSqlActivityRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Activity?> GetAsync(
        string userId,
        string activityKey,
        CancellationToken cancellationToken)
    {
        Guid parsedUserId = ParseUserId(userId);
        ActivityEntity? entity = await _dbContext.Activities
            .AsNoTracking()
            .SingleOrDefaultAsync(
                activity => activity.UserId == parsedUserId && activity.ActivityKey == activityKey,
                cancellationToken);
        return entity is null ? null : Deserialize(entity.PayloadJson);
    }

    public async Task<ActivityPage> GetPageAsync(
        string userId,
        ActivityListRequest request,
        CancellationToken cancellationToken)
    {
        Guid parsedUserId = ParseUserId(userId);
        IQueryable<ActivityEntity> query = _dbContext.Activities
            .AsNoTracking()
            .Where(activity => activity.UserId == parsedUserId);
        if (request.FromUtc is DateTimeOffset fromUtc)
        {
            query = query.Where(activity => activity.StartedAtUtc >= fromUtc);
        }

        if (request.ToExclusiveUtc is DateTimeOffset toExclusiveUtc)
        {
            query = query.Where(activity => activity.StartedAtUtc < toExclusiveUtc);
        }

        if (!string.IsNullOrWhiteSpace(request.SportTypeKey))
        {
            query = query.Where(activity => activity.SportTypeKey == request.SportTypeKey);
        }

        if (request.RunningOnly)
        {
            query = query.Where(activity => activity.SportTypeKey != null
                && (EF.Functions.ILike(activity.SportTypeKey, "%running%")
                    || EF.Functions.ILike(activity.SportTypeKey, @"%\_run", @"\")
                    || EF.Functions.ILike(activity.SportTypeKey, "run")));
        }

        if (!string.IsNullOrWhiteSpace(request.Cursor))
        {
            ActivityCursor cursor = DecodeCursor(request.Cursor);
            query = query.Where(activity => activity.StartedAtUtc < cursor.StartedAtUtc
                || (activity.StartedAtUtc == cursor.StartedAtUtc
                    && string.Compare(activity.ActivityKey, cursor.ActivityKey) < 0));
        }

        List<ActivityEntity> entities = await query
            .OrderByDescending(activity => activity.StartedAtUtc)
            .ThenByDescending(activity => activity.ActivityKey)
            .Take(request.Limit + 1)
            .ToListAsync(cancellationToken);
        bool hasNextPage = entities.Count > request.Limit;
        if (hasNextPage)
        {
            entities.RemoveAt(entities.Count - 1);
        }

        List<ActivityListItem> items = entities
            .Select(entity => new ActivityListItem(entity.ActivityKey, CreateSummary(entity)))
            .ToList();
        string? nextCursor = hasNextPage && entities.Count > 0
            ? EncodeCursor(entities[^1].ActivityKey, entities[^1].StartedAtUtc)
            : null;
        return new ActivityPage(items, nextCursor);
    }

    public async Task<IReadOnlyList<Activity>> GetForStatisticsAsync(
        string userId,
        DateTimeOffset fromUtc,
        DateTimeOffset toExclusiveUtc,
        CancellationToken cancellationToken)
    {
        Guid parsedUserId = ParseUserId(userId);
        List<string> payloads = await _dbContext.Activities
            .AsNoTracking()
            .Where(activity => activity.UserId == parsedUserId
                && activity.StartedAtUtc >= fromUtc
                && activity.StartedAtUtc < toExclusiveUtc)
            .Select(activity => activity.PayloadJson)
            .ToListAsync(cancellationToken);
        return payloads.Select(Deserialize).ToList();
    }

    public async Task SaveAsync(
        string userId,
        string activityKey,
        Activity activity,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(activity);
        Guid parsedUserId = ParseUserId(userId);
        ActivityEntity? entity = await _dbContext.Activities
            .SingleOrDefaultAsync(
                value => value.UserId == parsedUserId && value.ActivityKey == activityKey,
                cancellationToken);
        string payload = JsonSerializer.Serialize(activity);
        if (entity is null)
        {
            _dbContext.Activities.Add(CreateEntity(parsedUserId, activityKey, activity, payload));
        }
        else
        {
            entity.SourceActivityId = activity.SourceActivityId;
            entity.StartedAtUtc = activity.Time?.StartedAtUtc;
            entity.SportTypeKey = activity.Sport?.TypeKey;
            entity.PayloadJson = payload;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static ActivityEntity CreateEntity(
        Guid userId,
        string activityKey,
        Activity activity,
        string payload)
        => new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ActivityKey = activityKey,
            SourceActivityId = activity.SourceActivityId,
            StartedAtUtc = activity.Time?.StartedAtUtc,
            SportTypeKey = activity.Sport?.TypeKey,
            PayloadJson = payload
        };

    private static ActivitySummary CreateSummary(ActivityEntity entity)
    {
        Activity activity = Deserialize(entity.PayloadJson);
        return new ActivitySummary(
            entity.ActivityKey,
            entity.SourceActivityId,
            activity.Name,
            entity.StartedAtUtc,
            activity.DistanceMeters,
            activity.Time?.TimerDurationSeconds,
            activity.HeartRate?.AverageBpm,
            entity.SportTypeKey,
            activity.Time?.ElapsedDurationSeconds);
    }

    private static Activity Deserialize(string payload)
        => JsonSerializer.Deserialize<Activity>(payload)
            ?? throw new InvalidOperationException("The stored activity payload is invalid.");

    private static Guid ParseUserId(string userId)
        => Guid.TryParse(userId, out Guid parsedUserId)
            ? parsedUserId
            : throw new ArgumentException("The user identifier is invalid.", nameof(userId));

    private static string EncodeCursor(string activityKey, DateTimeOffset? startedAtUtc)
    {
        if (startedAtUtc is not DateTimeOffset timestamp)
        {
            throw new InvalidOperationException("An activity cursor requires a start timestamp.");
        }

        string json = JsonSerializer.Serialize(new ActivityCursor(CursorVersion, timestamp, activityKey));
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(json))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static ActivityCursor DecodeCursor(string cursor)
    {
        try
        {
            string padded = cursor.Replace('-', '+').Replace('_', '/');
            padded = padded.PadRight(padded.Length + (4 - padded.Length % 4) % 4, '=');
            ActivityCursor? decoded = JsonSerializer.Deserialize<ActivityCursor>(
                Encoding.UTF8.GetString(Convert.FromBase64String(padded)));
            if (decoded is null || decoded.Version != CursorVersion)
            {
                throw new ArgumentException("The activity cursor is invalid.", nameof(cursor));
            }

            return decoded;
        }
        catch (JsonException exception)
        {
            throw new ArgumentException("The activity cursor is invalid.", nameof(cursor), exception);
        }
        catch (FormatException exception)
        {
            throw new ArgumentException("The activity cursor is invalid.", nameof(cursor), exception);
        }
    }

    private sealed record ActivityCursor(int Version, DateTimeOffset StartedAtUtc, string ActivityKey);
}

