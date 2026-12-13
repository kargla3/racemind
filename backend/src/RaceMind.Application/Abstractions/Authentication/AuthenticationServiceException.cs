namespace RaceMind.Application.Abstractions.Authentication;

public sealed class AuthenticationServiceException : Exception
{
    public AuthenticationServiceException(AuthenticationFailure failure, TimeSpan? retryAfter = null)
    {
        Failure = failure;
        RetryAfter = retryAfter;
    }

    public AuthenticationFailure Failure { get; }

    public TimeSpan? RetryAfter { get; }
}
