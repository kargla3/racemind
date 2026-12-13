namespace RaceMind.Application.Abstractions.Activities;

public sealed record ActivityPage(
    IReadOnlyList<ActivityListItem> Items,
    string? NextCursor);
