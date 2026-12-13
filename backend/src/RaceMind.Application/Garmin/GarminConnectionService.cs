using RaceMind.Application.Abstractions.Garmin;

namespace RaceMind.Application.Garmin;

public sealed class GarminConnectionService : IGarminConnectionService
{
    private readonly IGarminCredentialStore _credentialStore;
    private readonly IGarminClient _garminClient;
    private readonly ISecretProtector _secretProtector;
    private readonly TimeProvider _timeProvider;

    public GarminConnectionService(
        IGarminCredentialStore credentialStore,
        IGarminClient garminClient,
        ISecretProtector secretProtector,
        TimeProvider timeProvider)
    {
        _credentialStore = credentialStore;
        _garminClient = garminClient;
        _secretProtector = secretProtector;
        _timeProvider = timeProvider;
    }

    public async Task<GarminConnectionStatus> GetStatusAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        GarminStoredCredential? credential = await _credentialStore.GetAsync(userId, cancellationToken);
        return ToStatus(credential);
    }

    public async Task<GarminConnectionStatus> SaveApiKeyAsync(
        string userId,
        string apiKey,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new ArgumentException("The Garmin API key is required.", nameof(apiKey));
        }

        await _garminClient.TestConnectionAsync(userId, apiKey, cancellationToken);

        string credentialVersion = Guid.NewGuid().ToString("D");
        string protectedApiKey = _secretProtector.Protect(apiKey, userId);
        await _credentialStore.SaveAsync(userId, protectedApiKey, credentialVersion, cancellationToken);

        return new GarminConnectionStatus(
            IsConfigured: true,
            CredentialVersion: credentialVersion,
            UpdatedAt: _timeProvider.GetUtcNow());
    }

    public Task DeleteAsync(string userId, CancellationToken cancellationToken)
        => _credentialStore.DeleteAsync(userId, cancellationToken);

    private static GarminConnectionStatus ToStatus(GarminStoredCredential? credential)
        => credential is null
            ? new GarminConnectionStatus(false, null, null)
            : new GarminConnectionStatus(true, credential.CredentialVersion, credential.UpdatedAt);
}
