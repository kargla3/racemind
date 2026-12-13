using RaceMind.Application.Activities;

namespace RaceMind.Application.Abstractions.Activities;

public interface IActivityDetailsService
{
    Task<Activity?> GetAsync(
        string userId,
        string activityKey,
        CancellationToken cancellationToken);
}
