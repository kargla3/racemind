namespace RaceMind.Application.Abstractions.Authentication;

public interface IAuthenticationService
{
    Task<AuthenticationTokens> RegisterAsync(string email, string password, CancellationToken cancellationToken);

    Task<AuthenticationTokens> LoginAsync(string email, string password, CancellationToken cancellationToken);
}
