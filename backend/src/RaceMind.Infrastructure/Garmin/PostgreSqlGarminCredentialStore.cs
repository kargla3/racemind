using Microsoft.EntityFrameworkCore;
using RaceMind.Application.Abstractions.Garmin;
using RaceMind.Infrastructure.Authentication;
using RaceMind.Infrastructure.Persistence;

namespace RaceMind.Infrastructure.Garmin;

public sealed class PostgreSqlGarminCredentialStore : IGarminCredentialStore
{
    private readonly ApplicationDbContext _dbContext;
    private readonly TimeProvider _timeProvider;
    private readonly PostgreSqlGarminAccountLock _accountLock;

    public PostgreSqlGarminCredentialStore(
        ApplicationDbContext dbContext, TimeProvider timeProvider, PostgreSqlGarminAccountLock accountLock)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
        _accountLock = accountLock;
    }

    public async Task<GarminStoredCredential?> GetAsync(string userId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(userId, out Guid parsedUserId))
        {
            return null;
        }

        GarminCredentialEntity? credential = await _dbContext.GarminCredentials
            .AsNoTracking()
            .SingleOrDefaultAsync(value => value.UserId == parsedUserId, cancellationToken);
        return credential is null
            ? null
            : new GarminStoredCredential(
                credential.EncryptedApiKey,
                credential.CredentialVersion,
                credential.UpdatedAt);
    }

    public Task SaveAsync(
        string userId,
        string encryptedApiKey,
        string credentialVersion,
        CancellationToken cancellationToken)
    {
        Guid parsedUserId = ParseUserId(userId);
        return _accountLock.RunAsync(parsedUserId, async () =>
        {
            await SaveCoreAsync(parsedUserId, encryptedApiKey, credentialVersion, cancellationToken);
            return true;
        }, cancellationToken);
    }

    private async Task SaveCoreAsync(
        Guid parsedUserId,
        string encryptedApiKey,
        string credentialVersion,
        CancellationToken cancellationToken)
    {
        GarminCredentialEntity? credential = await _dbContext.GarminCredentials
            .SingleOrDefaultAsync(value => value.UserId == parsedUserId, cancellationToken);
        if (credential is null)
        {
            ApplicationUser user = await _dbContext.Users
                .SingleAsync(value => value.Id == parsedUserId, cancellationToken);
            user.GarminInitialImportPending ??= true;
            _dbContext.GarminCredentials.Add(new GarminCredentialEntity
            {
                UserId = parsedUserId,
                EncryptedApiKey = encryptedApiKey,
                CredentialVersion = credentialVersion,
                UpdatedAt = _timeProvider.GetUtcNow()
            });
        }
        else
        {
            credential.EncryptedApiKey = encryptedApiKey;
            credential.CredentialVersion = credentialVersion;
            credential.UpdatedAt = _timeProvider.GetUtcNow();
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task DeleteAsync(string userId, CancellationToken cancellationToken)
    {
        Guid parsedUserId = ParseUserId(userId);
        return _accountLock.RunAsync(parsedUserId, () => _dbContext.GarminCredentials
            .Where(value => value.UserId == parsedUserId)
            .ExecuteDeleteAsync(cancellationToken), cancellationToken);
    }

    private static Guid ParseUserId(string userId)
        => Guid.TryParse(userId, out Guid parsedUserId)
            ? parsedUserId
            : throw new ArgumentException("The user identifier is invalid.", nameof(userId));
}
