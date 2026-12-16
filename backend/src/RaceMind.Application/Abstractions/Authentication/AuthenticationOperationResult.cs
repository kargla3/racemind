namespace RaceMind.Application.Abstractions.Authentication;

public enum AuthenticationOperationResult
{
    Success,
    InvalidEmail,
    InvalidCredentials,
    EmailAlreadyRegistered,
    InvalidPassword,
    TwoFactorRequired,
    InvalidRefreshToken,
    ProviderUnavailable
}
