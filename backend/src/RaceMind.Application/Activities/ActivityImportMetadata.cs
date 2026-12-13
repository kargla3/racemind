namespace RaceMind.Application.Activities;

public sealed record ActivityImportMetadata
{
    public DateTimeOffset? FirstImportedAtUtc { get; init; }

    public DateTimeOffset? LastImportedAtUtc { get; init; }

    public DateTimeOffset? SourceUpdatedAtUtc { get; init; }

    public string? MappingVersion { get; init; }

    public ActivityResourceStatus? DetailStatus { get; init; }

    public ActivityResourceStatus? WorkoutsStatus { get; init; }

    public ActivityResourceStatus? OriginalFileStatus { get; init; }

    public string? ActiveRevision { get; init; }

    public IReadOnlyDictionary<string, string>? FieldOrigins { get; init; }

    public IReadOnlyList<string>? QualityFlags { get; init; }

}

public enum ActivityResourceStatus
{
    NotFetched,
    Available,
    Unavailable,
    Failed
}
