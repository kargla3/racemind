using Microsoft.EntityFrameworkCore;
using RaceMind.Application.Abstractions.Garmin;
using RaceMind.Infrastructure.Authentication;
using RaceMind.Infrastructure.Persistence;

namespace RaceMind.Infrastructure.Garmin;

public sealed class PostgreSqlGarminCredentialStore : IGarminCredentialStore
{
    private readonly ApplicationDbContext _dbContext;
    private readonly TimeProvider _timeProvider;

    public PostgreSqlGarminCredentialStore(ApplicationDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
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

    public async Task SaveAsync(
        string userId,
        string encryptedApiKey,
        string credentialVersion,
        CancellationToken cancellationToken)
    {
        Guid parsedUserId = ParseUserId(userId);
        GarminCredentialEntity? credential = await _dbContext.GarminCredentials
            .SingleOrDefaultAsync(value => value.UserId == parsedUserId, cancellationToken);
        if (credential is null)
        {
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

    public async Task DeleteAsync(string userId, CancellationToken cancellationToken)
    {
        Guid parsedUserId = ParseUserId(userId);
        await _dbContext.GarminCredentials
            .Where(value => value.UserId == parsedUserId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    private static Guid ParseUserId(string userId)
        => Guid.TryParse(userId, out Guid parsedUserId)
            ? parsedUserId
            : throw new ArgumentException("The user identifier is invalid.", nameof(userId));
}
