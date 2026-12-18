using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using RaceMind.Application.Abstractions.Authentication;
using ApplicationAuthenticationService = RaceMind.Application.Abstractions.Authentication.IAuthenticationService;

namespace RaceMind.Infrastructure.Authentication;

public sealed class IdentityAuthenticationService : ApplicationAuthenticationService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IOptionsMonitor<BearerTokenOptions> _bearerTokenOptions;
    private readonly TimeProvider _timeProvider;

    public IdentityAuthenticationService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IOptionsMonitor<BearerTokenOptions> bearerTokenOptions,
        TimeProvider timeProvider)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _bearerTokenOptions = bearerTokenOptions;
        _timeProvider = timeProvider;
    }

    public async Task<AuthenticationOperationResult> RegisterAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ApplicationUser user = new();
        await _userManager.SetUserNameAsync(user, email);
        await _userManager.SetEmailAsync(user, email);
        IdentityResult result = await _userManager.CreateAsync(user, password);
        if (result.Succeeded)
        {
            return AuthenticationOperationResult.Success;
        }

        if (result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName"))
        {
            return AuthenticationOperationResult.EmailAlreadyRegistered;
        }

        if (result.Errors.Any(error => error.Code == "InvalidEmail"))
        {
            return AuthenticationOperationResult.InvalidEmail;
        }

        return AuthenticationOperationResult.InvalidPassword;
    }

    public async Task<AuthenticationOperationResult> LoginAsync(
        string email,
        string password,
        CancellationToken cancellationToken,
        string? signInScheme = null)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _signInManager.AuthenticationScheme = signInScheme ?? IdentityConstants.BearerScheme;
        SignInResult result = await _signInManager.PasswordSignInAsync(
            email,
            password,
            isPersistent: false,
            lockoutOnFailure: true);
        if (result.Succeeded)
        {
            return AuthenticationOperationResult.Success;
        }

        return result.RequiresTwoFactor
            ? AuthenticationOperationResult.TwoFactorRequired
            : AuthenticationOperationResult.InvalidCredentials;
    }

    public async Task<AuthenticationOperationResult> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken,
        string? signInScheme = null)
    {
        cancellationToken.ThrowIfCancellationRequested();
        AuthenticationTicket? refreshTicket;
        try
        {
            refreshTicket = _bearerTokenOptions
                .Get(IdentityConstants.BearerScheme)
                .RefreshTokenProtector
                .Unprotect(refreshToken);
        }
        catch (CryptographicException)
        {
            return AuthenticationOperationResult.InvalidRefreshToken;
        }

        if (refreshTicket?.Properties.ExpiresUtc is not DateTimeOffset expiresUtc
            || _timeProvider.GetUtcNow() >= expiresUtc
            || await _signInManager.ValidateSecurityStampAsync(refreshTicket.Principal)
                is not ApplicationUser user)
        {
            return AuthenticationOperationResult.InvalidRefreshToken;
        }

        ClaimsPrincipal principal = await _signInManager.CreateUserPrincipalAsync(user);
        await _signInManager.Context.SignInAsync(
            signInScheme ?? IdentityConstants.BearerScheme,
            principal,
            new AuthenticationProperties());
        return AuthenticationOperationResult.Success;
    }

    public async Task<AuthenticationOperationResult> LogoutAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ApplicationUser? user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return AuthenticationOperationResult.InvalidCredentials;
        }

        IdentityResult result = await _userManager.UpdateSecurityStampAsync(user);
        return result.Succeeded
            ? AuthenticationOperationResult.Success
            : AuthenticationOperationResult.ProviderUnavailable;
    }
}
