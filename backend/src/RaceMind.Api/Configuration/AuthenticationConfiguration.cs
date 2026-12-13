using System.Globalization;
using System.Security.Authentication;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.DataProtection;
using Google.Cloud.Firestore;
using RaceMind.Api.Authentication;
using RaceMind.Application.Abstractions.Authentication;
using RaceMind.Application.Abstractions.Activities;
using RaceMind.Application.Abstractions.Garmin;
using RaceMind.Application.Garmin;
using RaceMind.Application.Activities;
using RaceMind.Application.Abstractions.Statistics;
using RaceMind.Application.Statistics;
using RaceMind.Infrastructure.Authentication;
using RaceMind.Infrastructure.Activities;
using RaceMind.Infrastructure.Garmin;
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
        builder.Services.AddDataProtection();
        builder.Services.AddSingleton<ISecretProtector, DataProtectionSecretProtector>();
        builder.Services.AddHttpClient("GarminPersonal", client =>
        {
            client.BaseAddress = new Uri("https://personal.connectapi.garmin.com/");
            client.Timeout = TimeSpan.FromSeconds(15);
        })
        .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            SslProtocols = SslProtocols.Tls13
        })
        .RemoveAllLoggers();
        builder.Services.AddSingleton<IGarminTokenProvider, GarminTokenProvider>();
        builder.Services.AddSingleton<IGarminClient, GarminClient>();
        builder.Services.AddSingleton<IGarminCredentialStore>(_ =>
        {
            if (string.IsNullOrWhiteSpace(projectId))
            {
                throw new InvalidOperationException("Firebase:ProjectId is required for Firestore.");
            }

            return new FirestoreGarminCredentialStore(FirestoreDb.Create(projectId));
        });
        builder.Services.AddSingleton<IActivityRepository>(services =>
        {
            if (string.IsNullOrWhiteSpace(projectId))
            {
                throw new InvalidOperationException("Firebase:ProjectId is required for Firestore.");
            }

            return new FirestoreActivityRepository(FirestoreDb.Create(projectId));
        });
        builder.Services.AddScoped<IGarminConnectionService, GarminConnectionService>();
        builder.Services.AddScoped<IActivityImportService, ActivityImportService>();
        builder.Services.AddScoped<IActivityDetailsService, ActivityDetailsService>();
        builder.Services.AddScoped<IStatisticsService, StatisticsService>();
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
        builder.Services.AddExceptionHandler<GarminExceptionHandler>();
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
