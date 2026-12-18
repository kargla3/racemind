using Microsoft.EntityFrameworkCore;
using RaceMind.Application.Abstractions.Activities;
using RaceMind.Application.Activities;
using RaceMind.Infrastructure.Authentication;
using RaceMind.Infrastructure.Garmin;

namespace RaceMind.Infrastructure.Activities;

public sealed class PostgreSqlActivityImportService(
    ApplicationDbContext database,
    ActivityImportService importer,
    PostgreSqlGarminAccountLock accountLock) : IActivityImportService
{
    public Task<ActivityImportResult> ImportAsync(
        string userId,
        ActivityImportRequest request,
        CancellationToken cancellationToken)
        => accountLock.RunAsync(
            Guid.Parse(userId),
            () => importer.ImportAsync(userId, request, cancellationToken),
            cancellationToken);

    public Task<bool> ImportPendingHistoryAsync(Guid userId, CancellationToken cancellationToken)
        => accountLock.RunAsync(userId, async () =>
        {
            bool pending = await database.GarminCredentials.AnyAsync(
                value => value.UserId == userId && value.User.GarminInitialImportPending == true,
                cancellationToken);
            if (!pending)
            {
                return false;
            }

            ActivityImportResult result = await importer.ImportHistoryAsync(
                userId.ToString("D"), cancellationToken);
            if (result.Failed == 0)
            {
                await database.Users.Where(user => user.Id == userId)
                    .ExecuteUpdateAsync(update => update
                        .SetProperty(user => user.GarminInitialImportPending, false),
                        cancellationToken);
            }

            return true;
        }, cancellationToken);
}
