using RaceMind.Infrastructure.Authentication;

namespace RaceMind.Infrastructure.Persistence;

public sealed class ActivityEntity
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string ActivityKey { get; set; } = string.Empty;

    public string SourceActivityId { get; set; } = string.Empty;

    public DateTimeOffset? StartedAtUtc { get; set; }

    public string? SportTypeKey { get; set; }

    public string PayloadJson { get; set; } = string.Empty;

    public ApplicationUser User { get; set; } = null!;
}

