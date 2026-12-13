using System.Globalization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using RaceMind.Application.Abstractions.Garmin;

namespace RaceMind.Api.Authentication;

internal sealed class GarminExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;
    private readonly ILogger<GarminExceptionHandler> _logger;

    public GarminExceptionHandler(
        IProblemDetailsService problemDetailsService,
        ILogger<GarminExceptionHandler> logger)
    {
        _problemDetailsService = problemDetailsService;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not GarminServiceException garminException)
        {
            return false;
        }

        _logger.LogWarning(garminException, "Garmin request failed with {Failure}.", garminException.Failure);

        (int status, string title) = garminException.Failure switch
        {
            GarminServiceFailure.InvalidCredentials => (502, "Garmin rejected the stored API key."),
            GarminServiceFailure.RateLimited => (429, "Garmin rate limit was exceeded."),
            GarminServiceFailure.ProviderUnavailable => (503, "Garmin is temporarily unavailable."),
            _ => (502, "Garmin returned an unexpected response.")
        };

        httpContext.Response.StatusCode = status;
        if (garminException.RetryAfter is TimeSpan retryAfter)
        {
            httpContext.Response.Headers.RetryAfter =
                Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        }

        ProblemDetails problemDetails = new()
        {
            Status = status,
            Title = title
        };
        await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails
        });
        return true;
    }
}
