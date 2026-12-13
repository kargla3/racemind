namespace RaceMind.Application.Abstractions.Garmin;

public sealed class GarminServiceException : Exception
{
    public GarminServiceException(
        GarminServiceFailure failure,
        TimeSpan? retryAfter = null,
        Exception? innerException = null)
        : base("Garmin service request failed.", innerException)
    {
        Failure = failure;
        RetryAfter = retryAfter;
    }

    public GarminServiceFailure Failure { get; }

    public TimeSpan? RetryAfter { get; }
}
