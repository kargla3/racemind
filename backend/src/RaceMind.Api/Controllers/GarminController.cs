using Microsoft.AspNetCore.Mvc;
using RaceMind.Api.Garmin;
using RaceMind.Application.Abstractions.Activities;
using RaceMind.Application.Abstractions.Authentication;
using RaceMind.Application.Abstractions.Garmin;

namespace RaceMind.Api.Controllers;

[ApiController]
[Route("api/garmin")]
public sealed class GarminController : ControllerBase
{
    private readonly ICurrentUser _currentUser;
    private readonly IActivityImportService _activityImportService;
    private readonly IGarminClient _garminClient;
    private readonly IGarminConnectionService _connectionService;
    private readonly GarminSynchronizationWakeup _synchronizationWakeup;

    public GarminController(
        ICurrentUser currentUser,
        IActivityImportService activityImportService,
        IGarminClient garminClient,
        IGarminConnectionService connectionService,
        GarminSynchronizationWakeup synchronizationWakeup)
    {
        _currentUser = currentUser;
        _activityImportService = activityImportService;
        _garminClient = garminClient;
        _connectionService = connectionService;
        _synchronizationWakeup = synchronizationWakeup;
    }

    [HttpPut("connection")]
    [ProducesResponseType<GarminConnectionStatus>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<GarminConnectionStatus>> SaveConnectionAsync(
        GarminConnectionRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.ApiKey))
        {
            ModelState.AddModelError(nameof(request.ApiKey), "The Garmin API key is required.");
            return ValidationProblem(ModelState);
        }

        GarminConnectionStatus status = await _connectionService.SaveApiKeyAsync(
            _currentUser.UserId.ToString("D"),
            request.ApiKey,
            cancellationToken);
        _synchronizationWakeup.Notify();
        return Ok(status);
    }

    [HttpGet("connection")]
    [ProducesResponseType<GarminConnectionStatus>(StatusCodes.Status200OK)]
    public async Task<ActionResult<GarminConnectionStatus>> GetConnectionAsync(
        CancellationToken cancellationToken)
    {
        GarminConnectionStatus status = await _connectionService.GetStatusAsync(
            _currentUser.UserId.ToString("D"),
            cancellationToken);
        return Ok(status);
    }

    [HttpDelete("connection")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteConnectionAsync(CancellationToken cancellationToken)
    {
        await _connectionService.DeleteAsync(_currentUser.UserId.ToString("D"), cancellationToken);
        return NoContent();
    }

    [HttpPost("test")]
    [ProducesResponseType<GarminConnectionTestResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<GarminConnectionTestResult>> TestConnectionAsync(
        CancellationToken cancellationToken)
    {
        await _garminClient.TestConnectionAsync(_currentUser.UserId.ToString("D"), cancellationToken);
        return Ok(new GarminConnectionTestResult(true));
    }

    [HttpPost("import")]
    [ProducesResponseType<ActivityImportResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ActivityImportResult>> ImportAsync(
        ActivityImportRequest request,
        CancellationToken cancellationToken)
    {
        if (request.ToExclusive <= request.From)
        {
            ModelState.AddModelError(nameof(request.ToExclusive), "The end date must be after the start date.");
        }

        if (request.ToExclusive.DayNumber - request.From.DayNumber > 366)
        {
            ModelState.AddModelError(nameof(request.ToExclusive), "The import range cannot exceed 366 days.");
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        ActivityImportResult result = await _activityImportService.ImportAsync(
            _currentUser.UserId.ToString("D"),
            new Application.Abstractions.Activities.ActivityImportRequest(
                request.From,
                request.ToExclusive),
            cancellationToken);
        return Ok(result);
    }
}
