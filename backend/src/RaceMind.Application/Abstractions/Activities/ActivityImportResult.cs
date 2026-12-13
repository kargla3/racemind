namespace RaceMind.Application.Abstractions.Activities;

public sealed record ActivityImportResult(
    int Created,
    int Updated,
    int Unchanged,
    int Rejected,
    int Failed);
