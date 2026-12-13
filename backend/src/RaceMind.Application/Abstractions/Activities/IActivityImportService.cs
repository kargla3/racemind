namespace RaceMind.Application.Abstractions.Activities;

public interface IActivityImportService
{
    Task<ActivityImportResult> ImportAsync(
        string userId,
        ActivityImportRequest request,
        CancellationToken cancellationToken);
}
