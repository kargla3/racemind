using System.Globalization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using RaceMind.Application.Abstractions.Authentication;

namespace RaceMind.Api.Authentication;

internal sealed class AuthenticationExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;

    public AuthenticationExceptionHandler(IProblemDetailsService problemDetailsService)
    {
        _problemDetailsService = problemDetailsService;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not AuthenticationServiceException authenticationException)
        {
            return false;
        }

        (int status, string title) = authenticationException.Failure switch
        {
            AuthenticationFailure.InvalidEmail => (400, "Invalid email address."),
            AuthenticationFailure.RejectedPassword => (400, "The password does not meet the Firebase password policy."),
            AuthenticationFailure.EmailAlreadyRegistered => (409, "An account with this email already exists."),
            AuthenticationFailure.InvalidCredentials => (401, "Invalid email or password."),
            AuthenticationFailure.RateLimited => (429, "Too many authentication requests."),
            AuthenticationFailure.ProviderUnavailable => (503, "Authentication is temporarily unavailable."),
            _ => (502, "Authentication returned an unexpected response.")
        };

        httpContext.Response.StatusCode = status;
        httpContext.Response.Headers.CacheControl = "no-store";
        if (status == StatusCodes.Status401Unauthorized)
        {
            httpContext.Response.Headers.WWWAuthenticate = "Bearer";
        }

        if (status == StatusCodes.Status429TooManyRequests && authenticationException.RetryAfter is TimeSpan retryAfter)
        {
            httpContext.Response.Headers.RetryAfter =
                Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        }

        ProblemDetails problemDetails = authenticationException.Failure switch
        {
            AuthenticationFailure.InvalidEmail => CreateValidationProblem("email", title),
            AuthenticationFailure.RejectedPassword => CreateValidationProblem("password", title),
            _ => new ProblemDetails { Status = status, Title = title }
        };
        if (!await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails
        }))
        {
            await httpContext.Response.WriteAsJsonAsync(
                problemDetails, options: null, contentType: "application/problem+json", cancellationToken);
        }

        return true;
    }

    private static ValidationProblemDetails CreateValidationProblem(string field, string message)
        => new(new Dictionary<string, string[]> { [field] = [message] })
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "One or more validation errors occurred."
        };
}
