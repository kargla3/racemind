using RaceMind.Application.Abstractions.Garmin;
using RaceMind.Application.Garmin;
using Xunit;

namespace RaceMind.UnitTests.Garmin;

public sealed class GarminConnectionServiceTests
{
    [Fact]
    public async Task SaveApiKeyAsync_WhenGarminRejectsKey_DoesNotSaveCredentials()
    {
        var credentialStore = new FakeCredentialStore();
        var garminClient = new FakeGarminClient
        {
            Exception = new GarminServiceException(GarminServiceFailure.InvalidCredentials)
        };
        var service = CreateService(credentialStore, garminClient);

        await Assert.ThrowsAsync<GarminServiceException>(() => service.SaveApiKeyAsync(
            "user-1",
            "invalid-key",
            CancellationToken.None));

        Assert.False(credentialStore.WasSaved);
        Assert.Equal("invalid-key", garminClient.ApiKeyTested);
    }

    [Fact]
    public async Task SaveApiKeyAsync_WhenGarminAcceptsKey_SavesEncryptedCredentials()
    {
        var credentialStore = new FakeCredentialStore();
        var garminClient = new FakeGarminClient();
        var service = CreateService(credentialStore, garminClient);

        GarminConnectionStatus result = await service.SaveApiKeyAsync(
            "user-1",
            "valid-key",
            CancellationToken.None);

        Assert.True(credentialStore.WasSaved);
        Assert.Equal("user-1", credentialStore.UserId);
        Assert.Equal("protected:valid-key:user-1", credentialStore.EncryptedApiKey);
        Assert.Equal("valid-key", garminClient.ApiKeyTested);
        Assert.True(result.IsConfigured);
        Assert.Equal(credentialStore.CredentialVersion, result.CredentialVersion);
    }

    private static GarminConnectionService CreateService(
        FakeCredentialStore credentialStore,
        FakeGarminClient garminClient)
    {
        return new GarminConnectionService(
            credentialStore,
            garminClient,
            new FakeSecretProtector(),
            TimeProvider.System);
    }

    private sealed class FakeCredentialStore : IGarminCredentialStore
    {
        public bool WasSaved { get; private set; }

        public string? UserId { get; private set; }

        public string? EncryptedApiKey { get; private set; }

        public string? CredentialVersion { get; private set; }

        public Task<GarminStoredCredential?> GetAsync(
            string userId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult<GarminStoredCredential?>(null);
        }

        public Task SaveAsync(
            string userId,
            string encryptedApiKey,
            string credentialVersion,
            CancellationToken cancellationToken)
        {
            WasSaved = true;
            UserId = userId;
            EncryptedApiKey = encryptedApiKey;
            CredentialVersion = credentialVersion;
            return Task.CompletedTask;
        }

        public Task DeleteAsync(string userId, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class FakeGarminClient : IGarminClient
    {
        public Exception? Exception { get; init; }

        public string? ApiKeyTested { get; private set; }

        public Task<GarminSourceDocument> SearchActivitiesAsync(
            string userId,
            GarminActivitySearchRequest request,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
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
            ApiKeyTested = apiKey;
            if (Exception is not null)
            {
                throw Exception;
            }

            return Task.CompletedTask;
        }

        public Task TestConnectionAsync(string userId, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class FakeSecretProtector : ISecretProtector
    {
        public string Protect(string secret, string ownerId)
        {
            return $"protected:{secret}:{ownerId}";
        }

        public string Unprotect(string protectedSecret, string ownerId)
        {
            return protectedSecret;
        }
    }
}
