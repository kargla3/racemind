namespace RaceMind.Application.Abstractions.Garmin;

public sealed record GarminConnectionStatus(
    bool IsConfigured,
    string? CredentialVersion,
    DateTimeOffset? UpdatedAt);
