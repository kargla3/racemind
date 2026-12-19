using Microsoft.AspNetCore.Mvc;
using RaceMind.Application.Abstractions.Authentication;
using RaceMind.Application.Abstractions.Prediction;

namespace RaceMind.Api.Controllers;

[ApiController]
[Route("api/predictions")]
public sealed class PredictionsController : ControllerBase
{
    private readonly ICurrentUser _currentUser;
    private readonly IRacePredictionService _predictionService;

    public PredictionsController(
        ICurrentUser currentUser,
        IRacePredictionService predictionService)
    {
        _currentUser = currentUser;
        _predictionService = predictionService;
    }

    [HttpGet("activities/{activityId}")]
    [ProducesResponseType<PredictionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PredictionResponse>> GetActivityPredictionAsync(
        string activityId,
        [FromQuery] double[]? targetDistancesMeters,
        CancellationToken cancellationToken)
    {
        try
        {
            IReadOnlyList<double>? requestedTargets = targetDistancesMeters is { Length: > 0 }
                ? targetDistancesMeters
                : null;
            PredictionResponse? response = await _predictionService.GetActivityPredictionAsync(
                _currentUser.UserId.ToString("D"),
                activityId,
                requestedTargets,
                cancellationToken);
            return response is null ? NotFound() : Ok(response);
        }
        catch (InvalidOperationException exception)
        {
            return UnprocessableEntity(new ProblemDetails
            {
                Status = StatusCodes.Status422UnprocessableEntity,
                Title = "The activity cannot be used for prediction.",
                Detail = exception.Message
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid prediction request.",
                Detail = exception.Message
            });
        }
    }

    [HttpGet("overview")]
    [ProducesResponseType<PredictionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PredictionResponse>> GetOverviewAsync(
        int windowDays = 90,
        string? asOfActivityId = null,
        [FromQuery] double[]? targetDistancesMeters = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            IReadOnlyList<double>? requestedTargets = targetDistancesMeters is { Length: > 0 }
                ? targetDistancesMeters
                : null;
            PredictionResponse response = await _predictionService.GetOverviewAsync(
                _currentUser.UserId.ToString("D"),
                windowDays,
                asOfActivityId,
                requestedTargets,
                cancellationToken);
            return Ok(response);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid prediction request.",
                Detail = exception.Message
            });
        }
        catch (InvalidOperationException exception)
        {
            return UnprocessableEntity(new ProblemDetails
            {
                Status = StatusCodes.Status422UnprocessableEntity,
                Title = "The historical evaluation cannot be calculated.",
                Detail = exception.Message
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpGet("history")]
    [ProducesResponseType<PredictionHistoryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PredictionHistoryResponse>> GetHistoryAsync(
        int historyDays = 180,
        int windowDays = 90,
        [FromQuery] double[]? targetDistancesMeters = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            IReadOnlyList<double>? requestedTargets = targetDistancesMeters is { Length: > 0 }
                ? targetDistancesMeters
                : null;
            PredictionHistoryResponse response = await _predictionService.GetHistoryAsync(
                _currentUser.UserId.ToString("D"),
                historyDays,
                windowDays,
                requestedTargets,
                cancellationToken);
            return Ok(response);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid prediction history request.",
                Detail = exception.Message
            });
        }
    }

}

