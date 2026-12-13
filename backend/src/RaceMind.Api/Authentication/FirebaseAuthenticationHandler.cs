using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using RaceMind.Application.Abstractions.Authentication;

namespace RaceMind.Api.Authentication;

internal sealed class FirebaseAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly IIdentityTokenVerifier _tokenVerifier;

    public FirebaseAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IIdentityTokenVerifier tokenVerifier)
        : base(options, logger, encoder)
    {
        _tokenVerifier = tokenVerifier;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var values)
            || !AuthenticationHeaderValue.TryParse(values.FirstOrDefault(), out AuthenticationHeaderValue? header)
            || !string.Equals(header.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(header.Parameter))
        {
            return AuthenticateResult.NoResult();
        }

        try
        {
            VerifiedIdentity identity = await _tokenVerifier.VerifyAsync(header.Parameter, Context.RequestAborted);
            ClaimsIdentity claimsIdentity = new(
                [new Claim(ClaimTypes.NameIdentifier, identity.UserId)],
                Scheme.Name);
            return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(claimsIdentity), Scheme.Name));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Logger.LogWarning(exception, "Firebase ID token verification failed.");
            return AuthenticateResult.Fail("The Firebase ID token is invalid.");
        }
    }
}
