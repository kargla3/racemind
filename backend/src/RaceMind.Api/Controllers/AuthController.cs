using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RaceMind.Api.Authentication;
using RaceMind.Api.Configuration;
using RaceMind.Application.Abstractions.Authentication;

namespace RaceMind.Api.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting(AuthenticationConfiguration.RateLimitPolicy)]
[RequestSizeLimit(64 * 1024)]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthenticationService _authenticationService;
    private readonly ICurrentUser _currentUser;

    public AuthController(IAuthenticationService authenticationService, ICurrentUser currentUser)
    {
        _authenticationService = authenticationService;
        _currentUser = currentUser;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType<AuthenticationTokens>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthenticationTokens>> RegisterAsync(
        CredentialsRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Password.Length < 6)
        {
            ModelState.AddModelError("password", "The password must contain at least 6 characters.");
            return ValidationProblem(ModelState);
        }

        AuthenticationTokens tokens = await _authenticationService.RegisterAsync(
            request.Email, request.Password, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, tokens);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<AuthenticationTokens>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthenticationTokens>> LoginAsync(
        CredentialsRequest request,
        CancellationToken cancellationToken)
    {
        AuthenticationTokens tokens = await _authenticationService.LoginAsync(
            request.Email, request.Password, cancellationToken);
        return Ok(tokens);
    }

    [HttpGet("me")]
    [ProducesResponseType<object>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<object> Me()
    {
        return Ok(new { uid = _currentUser.UserId });
    }
}
