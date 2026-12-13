namespace RaceMind.Application.Abstractions.Authentication;

public interface IIdentityTokenVerifier
{
    Task<VerifiedIdentity> VerifyAsync(string idToken, CancellationToken cancellationToken);
}
