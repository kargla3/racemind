using Microsoft.AspNetCore.Mvc;
using RaceMind.Application.Abstractions.Authentication;
using RaceMind.Application.Abstractions.Garmin;

namespace RaceMind.Api.Controllers;

[ApiController]
[Route("api/garmin")]
public sealed class GarminController : ControllerBase
{
    private readonly ICurrentUser _currentUser;
    private readonly IGarminClient _garminClient;
    private readonly IGarminConnectionService _connectionService;

    public GarminController(
        ICurrentUser currentUser,
        IGarminClient garminClient,
        IGarminConnectionService connectionService)
    {
        _currentUser = currentUser;
        _garminClient = garminClient;
        _connectionService = connectionService;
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
            _currentUser.UserId,
            request.ApiKey,
            cancellationToken);
        return Ok(status);
    }

    [HttpGet("connection")]
    [ProducesResponseType<GarminConnectionStatus>(StatusCodes.Status200OK)]
    public async Task<ActionResult<GarminConnectionStatus>> GetConnectionAsync(
        CancellationToken cancellationToken)
    {
        GarminConnectionStatus status = await _connectionService.GetStatusAsync(
            _currentUser.UserId,
            cancellationToken);
        return Ok(status);
    }

    [HttpDelete("connection")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteConnectionAsync(CancellationToken cancellationToken)
    {
        await _connectionService.DeleteAsync(_currentUser.UserId, cancellationToken);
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
        await _garminClient.TestConnectionAsync(_currentUser.UserId, cancellationToken);
        return Ok(new GarminConnectionTestResult(true));
    }
}
