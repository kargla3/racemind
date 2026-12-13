using Google.Cloud.Firestore;
using RaceMind.Application.Abstractions.Activities;
using RaceMind.Application.Activities;
using System.Text;
using System.Text.Json;

namespace RaceMind.Infrastructure.Activities;

public sealed class FirestoreActivityRepository : IActivityRepository
{
    private const int CursorVersion = 1;
    private readonly FirestoreDb _firestoreDb;

    public FirestoreActivityRepository(FirestoreDb firestoreDb)
    {
        _firestoreDb = firestoreDb;
    }

    public async Task<Activity?> GetAsync(
        string userId,
        string activityKey,
        CancellationToken cancellationToken)
    {
        DocumentSnapshot snapshot = await GetDocumentReference(userId, activityKey)
            .GetSnapshotAsync(cancellationToken);
        return snapshot.Exists
            ? FirestoreActivitySerializer.Deserialize(snapshot.ToDictionary())
            : null;
    }

    public async Task<ActivityPage> GetPageAsync(
        string userId,
        ActivityListRequest request,
        CancellationToken cancellationToken)
    {
        Query query = _firestoreDb
            .Collection("users")
            .Document(userId)
            .Collection("activities");

        if (request.FromUtc is DateTimeOffset fromUtc)
        {
            query = query.WhereGreaterThanOrEqualTo(
                "time.startedAtUtc",
                Timestamp.FromDateTimeOffset(fromUtc));
        }

        if (request.ToExclusiveUtc is DateTimeOffset toExclusiveUtc)
        {
            query = query.WhereLessThan(
                "time.startedAtUtc",
                Timestamp.FromDateTimeOffset(toExclusiveUtc));
        }

        if (!string.IsNullOrWhiteSpace(request.SportTypeKey))
        {
            query = query.WhereEqualTo("sport.typeKey", request.SportTypeKey);
        }

        query = query
            .OrderByDescending("time.startedAtUtc")
            .OrderByDescending(FieldPath.DocumentId)
            .Limit(request.Limit + 1);

        if (!string.IsNullOrWhiteSpace(request.Cursor))
        {
            ActivityCursor cursor = DecodeCursor(request.Cursor);
            query = query.StartAfter(
                Timestamp.FromDateTimeOffset(cursor.StartedAtUtc),
                cursor.ActivityKey);
        }

        QuerySnapshot snapshot = await query.GetSnapshotAsync(cancellationToken);
        List<DocumentSnapshot> documents = snapshot.Documents.ToList();
        bool hasNextPage = documents.Count > request.Limit;
        if (hasNextPage)
        {
            documents.RemoveAt(documents.Count - 1);
        }

        var items = new List<ActivityListItem>(documents.Count);
        foreach (DocumentSnapshot document in documents)
        {
            Activity activity = FirestoreActivitySerializer.Deserialize(document.ToDictionary());
            items.Add(new ActivityListItem(
                document.Id,
                new ActivitySummary(
                    document.Id,
                    activity.SourceActivityId,
                    activity.Name,
                    activity.Time?.StartedAtUtc,
                    activity.DistanceMeters,
                    activity.Time?.TimerDurationSeconds,
                    activity.HeartRate?.AverageBpm,
                    activity.Sport?.TypeKey)));
        }

        string? nextCursor = hasNextPage && items.Count > 0
            ? EncodeCursor(items[^1].ActivityKey, items[^1].Activity.StartedAtUtc)
            : null;
        return new ActivityPage(items, nextCursor);
    }

    public async Task<IReadOnlyList<Activity>> GetForStatisticsAsync(
        string userId,
        DateTimeOffset fromUtc,
        DateTimeOffset toExclusiveUtc,
        CancellationToken cancellationToken)
    {
        CollectionReference collection = _firestoreDb
            .Collection("users")
            .Document(userId)
            .Collection("activities");
        QuerySnapshot timestampSnapshot = await collection
            .WhereGreaterThanOrEqualTo("time.startedAtUtc", Timestamp.FromDateTimeOffset(fromUtc))
            .WhereLessThan("time.startedAtUtc", Timestamp.FromDateTimeOffset(toExclusiveUtc))
            .GetSnapshotAsync(cancellationToken);
        QuerySnapshot stringSnapshot = await collection
            .WhereGreaterThanOrEqualTo("time.startedAtUtc", FormatTimestampString(fromUtc))
            .WhereLessThan("time.startedAtUtc", FormatTimestampString(toExclusiveUtc))
            .GetSnapshotAsync(cancellationToken);

        Dictionary<string, DocumentSnapshot> documents = timestampSnapshot.Documents
            .Concat(stringSnapshot.Documents)
            .ToDictionary(document => document.Id, document => document);

        return documents.Values
            .Select(document => FirestoreActivitySerializer.Deserialize(document.ToDictionary()))
            .ToList();
    }

    private static string FormatTimestampString(DateTimeOffset value)
        => value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:sszzz", System.Globalization.CultureInfo.InvariantCulture);

    public Task SaveAsync(
        string userId,
        string activityKey,
        Activity activity,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(activity);
        Dictionary<string, object> document = FirestoreActivitySerializer.Serialize(activity);
        return GetDocumentReference(userId, activityKey)
            .SetAsync(document, cancellationToken: cancellationToken);
    }

    private DocumentReference GetDocumentReference(string userId, string activityKey)
        => _firestoreDb
            .Collection("users")
            .Document(userId)
            .Collection("activities")
            .Document(activityKey);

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
            string json = Encoding.UTF8.GetString(Convert.FromBase64String(padded));
            ActivityCursor? decoded = JsonSerializer.Deserialize<ActivityCursor>(json);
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

    private sealed record ActivityCursor(
        int Version,
        DateTimeOffset StartedAtUtc,
        string ActivityKey);
}
