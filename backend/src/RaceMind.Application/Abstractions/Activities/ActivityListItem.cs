using RaceMind.Application.Activities;

namespace RaceMind.Application.Abstractions.Activities;

public sealed record ActivityListItem(
    string ActivityKey,
    ActivitySummary Activity);
