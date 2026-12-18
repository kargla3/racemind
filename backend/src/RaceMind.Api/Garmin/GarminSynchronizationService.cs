using Microsoft.EntityFrameworkCore;
using RaceMind.Application.Abstractions.Activities;
using RaceMind.Application.Abstractions.Garmin;
using RaceMind.Infrastructure.Activities;
using RaceMind.Infrastructure.Authentication;

namespace RaceMind.Api.Garmin;

internal sealed class GarminSynchronizationService(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    GarminSynchronizationWakeup wakeup,
    ILogger<GarminSynchronizationService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(10);
    private const int LookbackDays = 7;
    private sealed record Account(Guid UserId, bool InitialImportPending);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        DateTimeOffset nextCycle = timeProvider.GetUtcNow();
        while (!stoppingToken.IsCancellationRequested)
        {
            bool scheduled = timeProvider.GetUtcNow() >= nextCycle;
            try
            {
                await SynchronizeAsync(scheduled, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Could not load Garmin synchronization accounts.");
            }

            if (scheduled)
            {
                nextCycle = timeProvider.GetUtcNow() + Interval;
            }

            try
            {
                await wakeup.WaitAsync(nextCycle - timeProvider.GetUtcNow(), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private async Task SynchronizeAsync(bool scheduled, CancellationToken cancellationToken)
    {
        List<Account> accounts;
        await using (AsyncServiceScope scope = scopeFactory.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            accounts = await database.GarminCredentials
                .Where(credential => scheduled || credential.User.GarminInitialImportPending == true)
                .Select(credential => new Account(
                    credential.UserId, credential.User.GarminInitialImportPending == true))
                .ToListAsync(cancellationToken);
        }

        // Include tomorrow's date for activities Garmin classifies in a timezone ahead of UTC.
        DateOnly today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        ActivityImportRequest request = new(today.AddDays(1 - LookbackDays), today.AddDays(2));

        foreach (Account account in accounts)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
            try
            {
                var importer = scope.ServiceProvider.GetRequiredService<PostgreSqlActivityImportService>();
                if (account.InitialImportPending)
                {
                    await importer.ImportPendingHistoryAsync(account.UserId, cancellationToken);
                }
                else
                {
                    await importer.ImportAsync(account.UserId.ToString("D"), request, cancellationToken);
                }
            }
            catch (GarminServiceException exception)
            {
                logger.LogWarning(
                    "Automatic Garmin synchronization failed for account {UserId}: {Failure}.",
                    account.UserId,
                    exception.Failure);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogError(exception, "Could not synchronize Garmin account {UserId}.", account.UserId);
            }
        }
    }
}
