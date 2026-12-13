namespace RaceMind.Application.Abstractions.Garmin;

public interface IGarminCredentialStore
{
    Task<GarminStoredCredential?> GetAsync(string userId, CancellationToken cancellationToken);

    Task SaveAsync(
        string userId,
        string encryptedApiKey,
        string credentialVersion,
        CancellationToken cancellationToken);

    Task DeleteAsync(string userId, CancellationToken cancellationToken);
}
