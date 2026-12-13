namespace RaceMind.Application.Abstractions.Authentication;

public enum AuthenticationFailure
{
    InvalidEmail,
    RejectedPassword,
    EmailAlreadyRegistered,
    InvalidCredentials,
    RateLimited,
    InvalidProviderResponse,
    ProviderUnavailable
}
