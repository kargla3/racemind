namespace RaceMind.Api.Controllers;

public sealed record ActivityImportRequest(
    DateOnly From,
    DateOnly ToExclusive);
