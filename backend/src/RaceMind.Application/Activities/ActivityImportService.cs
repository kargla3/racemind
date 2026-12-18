using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using RaceMind.Application.Abstractions.Activities;
using RaceMind.Application.Abstractions.Garmin;

namespace RaceMind.Application.Activities;

public sealed class ActivityImportService : IActivityImportService
{
    private const int PageSize = 20;
    private const string SchemaVersion = "1";

    private readonly IGarminClient _garminClient;
    private readonly IActivityRepository _activityRepository;
    private readonly TimeProvider _timeProvider;
    public ActivityImportService(
        IGarminClient garminClient,
        IActivityRepository activityRepository,
        TimeProvider timeProvider)
    {
        _garminClient = garminClient;
        _activityRepository = activityRepository;
        _timeProvider = timeProvider;
    }

    public Task<ActivityImportResult> ImportAsync(
        string userId,
        ActivityImportRequest request,
        CancellationToken cancellationToken)
    {
        ValidateRequest(request);
        return ImportPagesAsync(userId, new GarminActivitySearchRequest
        {
            StartDate = request.From.ToString("yyyy-MM-dd"),
            EndDate = request.ToExclusive.AddDays(-1).ToString("yyyy-MM-dd")
        }, cancellationToken);
    }

    public Task<ActivityImportResult> ImportHistoryAsync(string userId, CancellationToken cancellationToken)
        => ImportPagesAsync(userId, new GarminActivitySearchRequest(), cancellationToken);

    private async Task<ActivityImportResult> ImportPagesAsync(
        string userId,
        GarminActivitySearchRequest search,
        CancellationToken cancellationToken)
    {
        int created = 0;
        int updated = 0;
        int unchanged = 0;
        int rejected = 0;
        int failed = 0;
        DateTimeOffset importedAt = _timeProvider.GetUtcNow();

        for (int page = 0; ; page++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            GarminSourceDocument sourcePage = await _garminClient.SearchActivitiesAsync(
                userId,
                search with
                {
                    Start = page * PageSize,
                    Limit = PageSize
                },
                cancellationToken);

            IReadOnlyList<JsonElement> activityItems = ReadActivityItems(sourcePage.Content);
            if (activityItems.Count == 0)
            {
                break;
            }

            foreach (JsonElement activityItem in activityItems)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    string? activityId = GetString(activityItem, "activityId");
                    if (string.IsNullOrWhiteSpace(activityId))
                    {
                        rejected++;
                        continue;
                    }

                    Activity activity = ActivityJsonMapper.MapListItem(
                        activityId,
                        activityItem,
                        importedAt,
                        SchemaVersion);
                    string activityKey = CreateActivityKey(activityId);
                    Activity? existing = await _activityRepository.GetAsync(
                        userId,
                        activityKey,
                        cancellationToken);

                    if (existing is not null && AreEquivalent(existing, activity))
                    {
                        unchanged++;
                        continue;
                    }

                    if (existing?.Import?.FirstImportedAtUtc is DateTimeOffset firstImportedAtUtc
                        && activity.Import is ActivityImportMetadata importMetadata)
                    {
                        activity = activity with
                        {
                            Import = importMetadata with
                            {
                                FirstImportedAtUtc = firstImportedAtUtc
                            }
                        };
                    }

                    await _activityRepository.SaveAsync(
                        userId,
                        activityKey,
                        activity,
                        cancellationToken);
                    if (existing is null)
                    {
                        created++;
                    }
                    else
                    {
                        updated++;
                    }
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (JsonException)
                {
                    rejected++;
                }
                catch (GarminServiceException)
                {
                    failed++;
                }
            }

            if (activityItems.Count < PageSize)
            {
                break;
            }
        }

        return new ActivityImportResult(created, updated, unchanged, rejected, failed);
    }

    private static IReadOnlyList<JsonElement> ReadActivityItems(byte[] content)
    {
        using JsonDocument document = JsonDocument.Parse(content);
        JsonElement collection = FindActivityCollection(document.RootElement);
        var activityItems = new List<JsonElement>();
        foreach (JsonElement item in collection.EnumerateArray())
        {
            activityItems.Add(item.Clone());
        }

        return activityItems;
    }

    private static JsonElement FindActivityCollection(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Array)
        {
            return root;
        }

        foreach (string propertyName in new[] { "activityList", "activities", "data" })
        {
            if (root.TryGetProperty(propertyName, out JsonElement value)
                && value.ValueKind == JsonValueKind.Array)
            {
                return value;
            }
        }

        throw new JsonException("Garmin activity list does not contain an activity array.");
    }

    private static string? GetString(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out JsonElement value)
            ? value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : value.ValueKind == JsonValueKind.Number
                    ? value.GetRawText()
                    : null
            : null;
    }

    private static string CreateActivityKey(string sourceActivityId)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes($"garmin:{sourceActivityId}"));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static bool AreEquivalent(Activity existing, Activity current)
    {
        Activity existingWithoutImportMetadata = existing with { Import = null };
        Activity currentWithoutImportMetadata = current with { Import = null };
        return JsonSerializer.Serialize(existingWithoutImportMetadata)
            == JsonSerializer.Serialize(currentWithoutImportMetadata);
    }

    private static void ValidateRequest(ActivityImportRequest request)
    {
        if (request.ToExclusive <= request.From)
        {
            throw new ArgumentException("The import end date must be after the start date.", nameof(request));
        }

        if (request.ToExclusive.DayNumber - request.From.DayNumber > 366)
        {
            throw new ArgumentException("The import range cannot exceed 366 days.", nameof(request));
        }
    }
}
