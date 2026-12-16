using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RaceMind.Api.Authentication;
using RaceMind.Api.Configuration;
using RaceMind.Application.Abstractions.Authentication;
using RaceMind.Infrastructure.Authentication;

namespace RaceMind.Api.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting(AuthenticationConfiguration.RateLimitPolicy)]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthenticationService _authenticationService;
    private readonly ICurrentUser _currentUser;
    private readonly UserManager<ApplicationUser> _userManager;

    public AuthController(
        IAuthenticationService authenticationService,
        ICurrentUser currentUser,
        UserManager<ApplicationUser> userManager)
    {
        _authenticationService = authenticationService;
        _currentUser = currentUser;
        _userManager = userManager;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        AuthenticationOperationResult result = await _authenticationService.RegisterAsync(
            request.Email,
            request.Password,
            cancellationToken);
        return result switch
        {
            AuthenticationOperationResult.Success => StatusCode(StatusCodes.Status201Created),
            AuthenticationOperationResult.EmailAlreadyRegistered => Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "An account with this email already exists."
            }),
            AuthenticationOperationResult.InvalidEmail => CreateValidationProblem(
                "email",
                "A valid email address is required."),
            _ => CreateValidationProblem(
                "password",
                "The password does not meet the Identity password policy.")
        };
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        AuthenticationOperationResult result = await _authenticationService.LoginAsync(
            request.Email,
            request.Password,
            cancellationToken);
        return result switch
        {
            AuthenticationOperationResult.Success => new EmptyResult(),
            AuthenticationOperationResult.TwoFactorRequired => Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "This account requires an authentication flow that is not enabled by this API."
            }),
            _ => Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Invalid email or password."
            })
        };
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RefreshAsync(
        RefreshRequest request,
        CancellationToken cancellationToken)
    {
        AuthenticationOperationResult result = await _authenticationService.RefreshAsync(
            request.RefreshToken,
            cancellationToken);
        return result == AuthenticationOperationResult.Success
            ? new EmptyResult()
            : Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "The refresh token is invalid or expired."
            });
    }

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> LogoutAsync(CancellationToken cancellationToken)
    {
        AuthenticationOperationResult result = await _authenticationService.LogoutAsync(
            _currentUser.UserId,
            cancellationToken);
        return result == AuthenticationOperationResult.Success
            ? NoContent()
            : Problem("The session could not be revoked.", statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    [HttpGet("me")]
    [ProducesResponseType<object>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<object>> MeAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ApplicationUser? user = await _userManager.FindByIdAsync(_currentUser.UserId.ToString());
        return user is null
            ? Unauthorized()
            : Ok(new { id = user.Id, email = user.Email });
    }

    private ActionResult CreateValidationProblem(string field, string message)
        => BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]> { [field] = [message] }));
}
