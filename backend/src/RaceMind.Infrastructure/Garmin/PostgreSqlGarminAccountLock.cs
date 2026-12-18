using Microsoft.EntityFrameworkCore;
using RaceMind.Infrastructure.Authentication;

namespace RaceMind.Infrastructure.Garmin;

public sealed class PostgreSqlGarminAccountLock(ApplicationDbContext database)
{
    public async Task<T> RunAsync<T>(
        Guid userId,
        Func<Task<T>> action,
        CancellationToken cancellationToken)
    {
        string lockName = $"racemind:garmin-import:{userId:D}";

        await database.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            await database.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_lock(hashtextextended({lockName}, 0))",
                cancellationToken);
            try
            {
                return await action();
            }
            finally
            {
                await database.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT pg_advisory_unlock(hashtextextended({lockName}, 0))",
                    CancellationToken.None);
            }
        }
        finally
        {
            await database.Database.CloseConnectionAsync();
        }
    }
}
