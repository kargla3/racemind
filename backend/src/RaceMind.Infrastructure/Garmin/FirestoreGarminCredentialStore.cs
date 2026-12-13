using Google.Cloud.Firestore;
using RaceMind.Application.Abstractions.Garmin;

namespace RaceMind.Infrastructure.Garmin;

public sealed class FirestoreGarminCredentialStore : IGarminCredentialStore
{
    private readonly FirestoreDb _firestoreDb;

    public FirestoreGarminCredentialStore(FirestoreDb firestoreDb)
    {
        _firestoreDb = firestoreDb;
    }

    public async Task<GarminStoredCredential?> GetAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        DocumentSnapshot snapshot = await GetDocumentReference(userId).GetSnapshotAsync(cancellationToken);
        if (!snapshot.Exists)
        {
            return null;
        }

        string encryptedApiKey = snapshot.GetValue<string>("encryptedApiKey");
        string credentialVersion = snapshot.GetValue<string>("credentialVersion");
        DateTimeOffset? updatedAt = snapshot.TryGetValue("updatedAt", out Timestamp timestamp)
            ? timestamp.ToDateTimeOffset()
            : null;

        return new GarminStoredCredential(encryptedApiKey, credentialVersion, updatedAt);
    }

    public Task SaveAsync(
        string userId,
        string encryptedApiKey,
        string credentialVersion,
        CancellationToken cancellationToken)
    {
        Dictionary<string, object> document = new()
        {
            ["encryptedApiKey"] = encryptedApiKey,
            ["credentialVersion"] = credentialVersion,
            ["updatedAt"] = FieldValue.ServerTimestamp
        };

        return GetDocumentReference(userId).SetAsync(document, cancellationToken: cancellationToken);
    }

    public Task DeleteAsync(string userId, CancellationToken cancellationToken)
        => GetDocumentReference(userId).DeleteAsync(cancellationToken: cancellationToken);

    private DocumentReference GetDocumentReference(string userId)
        => _firestoreDb
            .Collection("users")
            .Document(userId)
            .Collection("integrations")
            .Document("garmin");
}
