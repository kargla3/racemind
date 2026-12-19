using RaceMind.Application.Abstractions.Activities;
using RaceMind.Application.Activities;
using RaceMind.Application.Statistics;
using Xunit;

namespace RaceMind.UnitTests.Statistics;

public sealed class StatisticsServiceTests
{
    [Fact]
    public async Task GetWeeklyAsync_CalculatesDistanceAndWeightedPace()
    {
        var repository = new FakeActivityRepository(
            CreateActivity("one", new DateTimeOffset(2026, 1, 5, 8, 0, 0, TimeSpan.Zero), 5000, 1500),
            CreateActivity("two", new DateTimeOffset(2026, 1, 6, 8, 0, 0, TimeSpan.Zero), 10000, 3600));
        var service = new StatisticsService(repository, TimeProvider.System);

        WeeklyStatisticsResponse result = await service.GetWeeklyAsync(
            "user-1",
            new DateTimeOffset(2026, 1, 5, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 1, 12, 0, 0, 0, TimeSpan.Zero),
            CancellationToken.None);

        WeeklyStatistics week = Assert.Single(result.Weeks);
        Assert.Equal(2, week.ActivityCount);
        Assert.Equal(15000, week.DistanceMeters);
        Assert.Equal(5100, week.TotalDurationSeconds);
        Assert.Equal(340, week.WeightedAveragePaceSecondsPerKilometer);
        Assert.False(week.HasIncompleteData);
    }

    private static Activity CreateActivity(
        string id,
        DateTimeOffset startedAtUtc,
        double distanceMeters,
        double durationSeconds)
    {
        return new Activity
        {
            SchemaVersion = "1",
            Provider = "Garmin",
            SourceActivityId = id,
            Sport = new ActivitySport(null, "running", null),
            DistanceMeters = distanceMeters,
            Time = new ActivityTime
            {
                StartedAtUtc = startedAtUtc,
                TimerDurationSeconds = durationSeconds
            }
        };
    }

    [Fact]
    public async Task GetWeeklyAsync_ExcludesNonRunningActivities()
    {
        var repository = new FakeActivityRepository(
            CreateActivity("run", new DateTimeOffset(2026, 1, 5, 8, 0, 0, TimeSpan.Zero), 5000, 1500),
            CreateActivity("walk", new DateTimeOffset(2026, 1, 6, 8, 0, 0, TimeSpan.Zero), 3000, 1800) with
            {
                Sport = new ActivitySport(null, "walking", null)
            });
        var service = new StatisticsService(repository, TimeProvider.System);

        WeeklyStatisticsResponse result = await service.GetWeeklyAsync(
            "user-1",
            new DateTimeOffset(2026, 1, 5, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 1, 12, 0, 0, 0, TimeSpan.Zero),
            CancellationToken.None);

        WeeklyStatistics week = Assert.Single(result.Weeks);
        Assert.Equal(1, week.ActivityCount);
        Assert.Equal(5000, week.DistanceMeters);
        Assert.Equal(1500, week.TotalDurationSeconds);
    }

    private sealed class FakeActivityRepository : IActivityRepository
    {
        private readonly IReadOnlyList<Activity> _activities;

        public FakeActivityRepository(params Activity[] activities)
        {
            _activities = activities;
        }

        public Task<ActivityPage> GetPageAsync(
            string userId,
            ActivityListRequest request,
            CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<Activity?> GetAsync(
            string userId,
            string activityKey,
            CancellationToken cancellationToken)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<Activity>> GetForStatisticsAsync(
            string userId,
            DateTimeOffset fromUtc,
            DateTimeOffset toExclusiveUtc,
            CancellationToken cancellationToken)
            => Task.FromResult(_activities);

        public Task SaveAsync(
            string userId,
            string activityKey,
            Activity activity,
            CancellationToken cancellationToken)
            => throw new NotSupportedException();
    }
}
