using Microsoft.AspNetCore.Mvc;
using RaceMind.Application.Abstractions.Authentication;
using RaceMind.Application.Abstractions.Statistics;
using RaceMind.Application.Statistics;

namespace RaceMind.Api.Controllers;

[ApiController]
[Route("api/statistics")]
public sealed class StatisticsController : ControllerBase
{
    private readonly ICurrentUser _currentUser;
    private readonly IStatisticsService _statisticsService;

    public StatisticsController(
        ICurrentUser currentUser,
        IStatisticsService statisticsService)
    {
        _currentUser = currentUser;
        _statisticsService = statisticsService;
    }

    [HttpGet("weekly")]
    [ProducesResponseType<WeeklyStatisticsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<WeeklyStatisticsResponse>> GetWeeklyAsync(
        DateTimeOffset? from,
        DateTimeOffset? toExclusive,
        CancellationToken cancellationToken)
    {
        if (from is DateTimeOffset fromUtc
            && toExclusive is DateTimeOffset toUtc
            && toUtc <= fromUtc)
        {
            ModelState.AddModelError(nameof(toExclusive), "The end date must be after the start date.");
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        WeeklyStatisticsResponse result = await _statisticsService.GetWeeklyAsync(
            _currentUser.UserId.ToString("D"),
            from,
            toExclusive,
            cancellationToken);
        return Ok(result);
    }

    [HttpGet("volume-change")]
    [ProducesResponseType<VolumeChangeResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<VolumeChangeResponse>> GetVolumeChangeAsync(
        DateTimeOffset? weekStart,
        CancellationToken cancellationToken)
    {
        VolumeChangeResponse result = await _statisticsService.GetVolumeChangeAsync(
            _currentUser.UserId.ToString("D"),
            weekStart,
            cancellationToken);
        return Ok(result);
    }
}
