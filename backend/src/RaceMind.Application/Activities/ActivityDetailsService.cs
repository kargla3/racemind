using RaceMind.Application.Abstractions.Activities;
using RaceMind.Application.Abstractions.Garmin;

namespace RaceMind.Application.Activities;

public sealed class ActivityDetailsService : IActivityDetailsService
{
    private readonly IActivityRepository _activityRepository;
    private readonly IGarminClient _garminClient;
    private readonly TimeProvider _timeProvider;

    public ActivityDetailsService(
        IActivityRepository activityRepository,
        IGarminClient garminClient,
        TimeProvider timeProvider)
    {
        _activityRepository = activityRepository;
        _garminClient = garminClient;
        _timeProvider = timeProvider;
    }

    public async Task<Activity?> GetAsync(
        string userId,
        string activityKey,
        CancellationToken cancellationToken)
    {
        Activity? storedActivity = await _activityRepository.GetAsync(
            userId,
            activityKey,
            cancellationToken);
        if (storedActivity is null)
        {
            return null;
        }

        GarminSourceDocument details = await _garminClient.GetActivityDetailsAsync(
            userId,
            storedActivity.SourceActivityId,
            cancellationToken);
        Activity activity = ActivityJsonMapper.Map(
            storedActivity.SourceActivityId,
            details.Content,
            _timeProvider.GetUtcNow(),
            storedActivity.SchemaVersion);

        ActivityImportMetadata? importMetadata = activity.Import;
        return activity with
        {
            Import = importMetadata is null
                ? null
                : importMetadata with
            {
                FirstImportedAtUtc = storedActivity.Import?.FirstImportedAtUtc,
                DetailStatus = ActivityResourceStatus.Available
            }
        };
    }
}
