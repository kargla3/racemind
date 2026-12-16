namespace RaceMind.Application.Abstractions.Authentication;

public interface IAuthenticationService
{
    Task<AuthenticationOperationResult> RegisterAsync(
        string email,
        string password,
        CancellationToken cancellationToken);

    Task<AuthenticationOperationResult> LoginAsync(
        string email,
        string password,
        CancellationToken cancellationToken);

    Task<AuthenticationOperationResult> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken);

    Task<AuthenticationOperationResult> LogoutAsync(
        Guid userId,
        CancellationToken cancellationToken);
}
