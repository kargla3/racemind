using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using RaceMind.Api.Authentication;
using RaceMind.Application.Abstractions.Authentication;
using RaceMind.Infrastructure.Authentication;
using ApplicationAuthenticationService = RaceMind.Application.Abstractions.Authentication.IAuthenticationService;

namespace RaceMind.Api.Configuration;

internal static class AuthenticationConfiguration
{
    public const string RateLimitPolicy = "authentication";

    public static void AddRaceMindAuthentication(this WebApplicationBuilder builder)
    {
        if (builder.Configuration.GetValue<bool>("Firebase:UseAuthEmulator")
            || !string.IsNullOrWhiteSpace(builder.Configuration["FIREBASE_AUTH_EMULATOR_HOST"]))
        {
            throw new InvalidOperationException("Remove the Firebase Authentication emulator settings before starting the API.");
        }

        string? apiKey = builder.Configuration["Firebase:ApiKey"];
        string? projectId = builder.Configuration["Firebase:ProjectId"];

        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<ICurrentUser, CurrentUser>();
        builder.Services.AddSingleton<IIdentityTokenVerifier>(_ => new FirebaseIdentityTokenVerifier(projectId));
        builder.Services.AddAuthentication("FirebaseBearer")
            .AddScheme<AuthenticationSchemeOptions, FirebaseAuthenticationHandler>("FirebaseBearer", _ => { });
        builder.Services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder("FirebaseBearer")
                .RequireAuthenticatedUser()
                .Build();
        });
        builder.Services.AddHttpClient("FirebaseAuthentication", client =>
            {
                client.BaseAddress = new Uri("https://identitytoolkit.googleapis.com/v1/");
                client.Timeout = TimeSpan.FromSeconds(10);
            })
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false
            })
            .RemoveAllLoggers()
            .AddTypedClient<ApplicationAuthenticationService>((client, services) =>
                new FirebaseAuthenticationService(client, apiKey, services.GetRequiredService<TimeProvider>()));

        builder.Services.AddExceptionHandler<AuthenticationExceptionHandler>();
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(RateLimitPolicy, context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(1)
                    }));
            options.OnRejected = async (context, cancellationToken) =>
            {
                HttpContext httpContext = context.HttpContext;
                httpContext.Response.Headers.CacheControl = "no-store";
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
                {
                    httpContext.Response.Headers.RetryAfter =
                        Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                }

                await httpContext.Response.WriteAsJsonAsync(
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Too many authentication requests."
                    },
                    options: null,
                    contentType: "application/problem+json",
                    cancellationToken);
            };
        });
    }
}
