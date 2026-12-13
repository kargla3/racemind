namespace RaceMind.Application.Activities;

public sealed record ActivitySport(
    string? TypeId,
    string? TypeKey,
    string? ParentTypeId);

public sealed record ActivityEvent(string? TypeKey);

public sealed record ActivityRelationship(
    string? ParentSourceActivityId,
    bool? IsMultisportParent);

public sealed record ActivityFlags(
    bool? IsManual,
    bool? IsFavorite,
    bool? IsPersonalRecord,
    bool? IsOriginal,
    bool? IsTrimmed,
    bool? IsElevationCorrected);
