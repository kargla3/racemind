using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace RaceMind.Api.Authentication;

internal sealed class BrowserTokenHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IOptionsMonitor<BearerTokenOptions> bearerOptions,
    TimeProvider timeProvider,
    IWebHostEnvironment environment)
    : SignInAuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    internal const string SchemeName = "RaceMind.Browser";
    internal const string RefreshCookie = "RaceMind.Refresh";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        => Task.FromResult(AuthenticateResult.NoResult());

    protected override Task HandleSignInAsync(ClaimsPrincipal user, AuthenticationProperties? properties)
    {
        BearerTokenOptions bearer = bearerOptions.Get(IdentityConstants.BearerScheme);
        DateTimeOffset now = timeProvider.GetUtcNow();
        AuthenticationProperties accessProperties = properties ?? new();
        accessProperties.ExpiresUtc = now + bearer.BearerTokenExpiration;
        AuthenticationProperties refreshProperties = new()
        {
            ExpiresUtc = now + bearer.RefreshTokenExpiration
        };
        string accessToken = bearer.BearerTokenProtector.Protect(
            new AuthenticationTicket(user, accessProperties, $"{IdentityConstants.BearerScheme}:AccessToken"));
        string refreshToken = bearer.RefreshTokenProtector.Protect(
            new AuthenticationTicket(user, refreshProperties, $"{IdentityConstants.BearerScheme}:RefreshToken"));

        Response.Cookies.Append(RefreshCookie, refreshToken, CreateCookieOptions());
        Response.Headers.CacheControl = "no-store";
        return Response.WriteAsJsonAsync(new
        {
            tokenType = "Bearer",
            accessToken,
            userId = user.FindFirstValue(ClaimTypes.NameIdentifier),
            expiresIn = (long)bearer.BearerTokenExpiration.TotalSeconds
        }, Context.RequestAborted);
    }

    protected override Task HandleSignOutAsync(AuthenticationProperties? properties)
    {
        Response.Cookies.Delete(RefreshCookie, CreateCookieOptions());
        return Task.CompletedTask;
    }

    private CookieOptions CreateCookieOptions() => new()
    {
        Path = Request.PathBase.Add("/api/auth").Value,
        HttpOnly = true,
        SameSite = SameSiteMode.Strict,
        Secure = Request.IsHttps || !environment.IsDevelopment()
    };
}
