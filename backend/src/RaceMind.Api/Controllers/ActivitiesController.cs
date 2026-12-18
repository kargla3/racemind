using Microsoft.AspNetCore.Mvc;
using RaceMind.Application.Abstractions.Activities;
using RaceMind.Application.Abstractions.Authentication;
using RaceMind.Application.Activities;

namespace RaceMind.Api.Controllers;

[ApiController]
[Route("api/activities")]
public sealed class ActivitiesController : ControllerBase
{
    private readonly ICurrentUser _currentUser;
    private readonly IActivityRepository _activityRepository;
    private readonly IActivityDetailsService _activityDetailsService;

    public ActivitiesController(
        ICurrentUser currentUser,
        IActivityRepository activityRepository,
        IActivityDetailsService activityDetailsService)
    {
        _currentUser = currentUser;
        _activityRepository = activityRepository;
        _activityDetailsService = activityDetailsService;
    }

    [HttpGet]
    [ProducesResponseType<ActivityPage>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ActivityPage>> ListAsync(
        DateTimeOffset? from,
        DateTimeOffset? toExclusive,
        int limit = 20,
        string? cursor = null,
        string? sportTypeKey = null,
        CancellationToken cancellationToken = default,
        bool runningOnly = false)
    {
        if (limit is < 1 or > 100)
        {
            ModelState.AddModelError(nameof(limit), "The limit must be between 1 and 100.");
        }

        if (from is DateTimeOffset fromUtc
            && toExclusive is DateTimeOffset toExclusiveUtc
            && toExclusiveUtc <= fromUtc)
        {
            ModelState.AddModelError(nameof(toExclusive), "The end date must be after the start date.");
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        ActivityPage page = await _activityRepository.GetPageAsync(
            _currentUser.UserId.ToString("D"),
            new ActivityListRequest(from, toExclusive, limit, cursor, sportTypeKey, runningOnly),
            cancellationToken);
        return Ok(page);
    }

    [HttpGet("{activityKey}")]
    [ProducesResponseType<Activity>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Activity>> GetAsync(
        string activityKey,
        CancellationToken cancellationToken)
    {
        Activity? activity = await _activityRepository.GetAsync(
            _currentUser.UserId.ToString("D"),
            activityKey,
            cancellationToken);
        return activity is null ? NotFound() : Ok(activity);
    }

    [HttpGet("{activityKey}/details")]
    [ProducesResponseType<Activity>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> GetDetailsAsync(
        string activityKey,
        CancellationToken cancellationToken)
    {
        Activity? activity = await _activityRepository.GetAsync(
            _currentUser.UserId.ToString("D"),
            activityKey,
            cancellationToken);
        if (activity is null)
        {
            return NotFound();
        }

        Activity? details = await _activityDetailsService.GetAsync(
            _currentUser.UserId.ToString("D"),
            activityKey,
            cancellationToken);
        return details is null ? NotFound() : Ok(details);
    }
}
