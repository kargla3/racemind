namespace RaceMind.Application.Abstractions.Garmin;

public enum GarminServiceFailure
{
    InvalidCredentials,
    RateLimited,
    ProviderUnavailable,
    InvalidProviderResponse
}
