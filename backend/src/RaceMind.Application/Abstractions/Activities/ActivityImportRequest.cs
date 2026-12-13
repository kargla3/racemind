namespace RaceMind.Application.Abstractions.Activities;

public sealed record ActivityImportRequest(
    DateOnly From,
    DateOnly ToExclusive);
