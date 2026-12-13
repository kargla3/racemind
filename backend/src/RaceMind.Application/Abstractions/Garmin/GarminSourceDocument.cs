namespace RaceMind.Application.Abstractions.Garmin;

public sealed record GarminSourceDocument(
    string ResourceKind,
    byte[] Content,
    string? ContentType);
