namespace RaceMind.Application.Abstractions.Garmin;

public sealed record GarminStoredCredential(
    string EncryptedApiKey,
    string CredentialVersion,
    DateTimeOffset? UpdatedAt);
