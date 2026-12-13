using System.Text;
using RaceMind.Application.Abstractions.Activities;
using RaceMind.Application.Abstractions.Garmin;
using RaceMind.Application.Activities;
using Xunit;

namespace RaceMind.UnitTests.Activities;

public sealed class ActivityImportServiceTests
{
    [Fact]
    public async Task ImportAsync_ImportsActivityDetailsIntoRepository()
    {
        var repository = new FakeActivityRepository();
        var garminClient = new FakeGarminClient();
        var service = new ActivityImportService(
            garminClient,
            repository,
            TimeProvider.System);

        ActivityImportResult result = await service.ImportAsync(
            "user-1",
            new ActivityImportRequest(
                new DateOnly(2026, 1, 1),
                new DateOnly(2026, 1, 2)),
            CancellationToken.None);

        Assert.Equal(1, result.Created);
        Assert.Equal(0, result.Failed);
        Assert.NotNull(repository.SavedActivity);
        Assert.Equal("123", repository.SavedActivity!.SourceActivityId);
        Assert.Equal("Morning run", repository.SavedActivity.Name);
        Assert.Equal(1000, repository.SavedActivity.DistanceMeters);
        Assert.Equal("running", repository.SavedActivity.Sport?.TypeKey);
    }

    [Fact]
    public async Task ImportAsync_WhenActivityIsUnchanged_SkipsSecondSave()
    {
        var repository = new FakeActivityRepository();
        var service = new ActivityImportService(
            new FakeGarminClient(),
            repository,
            TimeProvider.System);
        ActivityImportRequest request = new(
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 1, 2));

        await service.ImportAsync("user-1", request, CancellationToken.None);
        ActivityImportResult result = await service.ImportAsync("user-1", request, CancellationToken.None);

        Assert.Equal(1, result.Unchanged);
        Assert.Equal(1, repository.SaveCount);
    }

    private sealed class FakeActivityRepository : IActivityRepository
    {
        private readonly Dictionary<string, Activity> _activities = new();

        public Activity? SavedActivity { get; private set; }

        public int SaveCount { get; private set; }

        public Task<ActivityPage> GetPageAsync(
            string userId,
            ActivityListRequest request,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<Activity?> GetAsync(
            string userId,
            string activityKey,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(_activities.TryGetValue(activityKey, out Activity? activity) ? activity : null);
        }

        public Task<IReadOnlyList<Activity>> GetForStatisticsAsync(
            string userId,
            DateTimeOffset fromUtc,
            DateTimeOffset toExclusiveUtc,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<Activity>>(_activities.Values.ToList());
        }

        public Task SaveAsync(
            string userId,
            string activityKey,
            Activity activity,
            CancellationToken cancellationToken)
        {
            SavedActivity = activity;
            _activities[activityKey] = activity;
            SaveCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeGarminClient : IGarminClient
    {
        public Task<GarminSourceDocument> SearchActivitiesAsync(
            string userId,
            GarminActivitySearchRequest request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(new GarminSourceDocument(
                "listItem",
                Encoding.UTF8.GetBytes(
                    "[{\"activityId\":123,\"activityName\":\"Morning run\",\"distance\":1000," +
                    "\"activityType\":{\"typeId\":\"1\",\"typeKey\":\"running\"}}]"),
                "application/json"));
        }

        public Task<GarminSourceDocument> GetActivityDetailsAsync(
            string userId,
            string sourceActivityId,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<GarminSourceDocument> GetActivityWorkoutsAsync(
            string userId,
            string sourceActivityId,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<GarminSourceDocument> DownloadActivityAsync(
            string userId,
            string sourceActivityId,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task TestConnectionAsync(
            string userId,
            string apiKey,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task TestConnectionAsync(string userId, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }
    }
}
