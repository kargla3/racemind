using RaceMind.Application.Activities;

namespace RaceMind.Application.Abstractions.Activities;

public interface IActivityRepository
{
    Task<ActivityPage> GetPageAsync(
        string userId,
        ActivityListRequest request,
        CancellationToken cancellationToken);

    Task<Activity?> GetAsync(
        string userId,
        string activityKey,
        CancellationToken cancellationToken);

    Task SaveAsync(
        string userId,
        string activityKey,
        Activity activity,
        CancellationToken cancellationToken);
}
