using System.Globalization;
using System.Security.Authentication;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceMind.Api.Authentication;
using RaceMind.Api.Garmin;
using RaceMind.Application.Abstractions.Activities;
using RaceMind.Application.Abstractions.Authentication;
using RaceMind.Application.Abstractions.Garmin;
using RaceMind.Application.Abstractions.Prediction;
using RaceMind.Application.Abstractions.Statistics;
using RaceMind.Application.Activities;
using RaceMind.Application.Garmin;
using RaceMind.Application.Prediction;
using RaceMind.Application.Statistics;
using RaceMind.Infrastructure.Activities;
using RaceMind.Infrastructure.Authentication;
using RaceMind.Infrastructure.Garmin;
using RaceMind.Infrastructure.Prediction;

namespace RaceMind.Api.Configuration;

internal static class AuthenticationConfiguration
{
    public const string RateLimitPolicy = "authentication";

    public static void AddRaceMindAuthentication(this WebApplicationBuilder builder)
    {
        string? connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required for ASP.NET Core Identity.");
        }

        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddDataProtection();
        builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(connectionString));
        builder.Services.AddIdentityApiEndpoints<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 6;
                options.Password.RequireDigit = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireLowercase = false;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<ApplicationDbContext>();
        builder.Services.AddAuthentication()
            .AddScheme<AuthenticationSchemeOptions, BrowserTokenHandler>(
                BrowserTokenHandler.SchemeName, _ => { });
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
        builder.Services.AddScoped<IGarminTokenProvider, GarminTokenProvider>();
        builder.Services.AddScoped<IGarminClient, GarminClient>();
        builder.Services.AddScoped<IGarminCredentialStore, PostgreSqlGarminCredentialStore>();
        builder.Services.AddScoped<IActivityRepository, PostgreSqlActivityRepository>();
        builder.Services.AddScoped<IGarminConnectionService, GarminConnectionService>();
        builder.Services.AddScoped<ActivityImportService>();
        builder.Services.AddScoped<PostgreSqlGarminAccountLock>();
        builder.Services.AddScoped<PostgreSqlActivityImportService>();
        builder.Services.AddScoped<IActivityImportService>(services =>
            services.GetRequiredService<PostgreSqlActivityImportService>());
        builder.Services.AddSingleton<GarminSynchronizationWakeup>();
        builder.Services.AddHostedService<GarminSynchronizationService>();
        builder.Services.AddScoped<IActivityDetailsService, ActivityDetailsService>();
        builder.Services.AddScoped<IStatisticsService, StatisticsService>();
        PredictionOptions predictionOptions = new();
        builder.Services.AddSingleton(predictionOptions);
        builder.Services.AddScoped<IPredictionActivityReader, PostgreSqlPredictionActivityReader>();
        builder.Services.AddScoped<IRacePredictionStrategy, RiegelPredictionStrategy>();
        builder.Services.AddScoped<IPredictionAggregator, PredictionAggregator>();
        builder.Services.AddScoped<IRacePredictionService, RacePredictionService>();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<ICurrentUser, CurrentUser>();
        builder.Services.AddScoped<
            RaceMind.Application.Abstractions.Authentication.IAuthenticationService,
            IdentityAuthenticationService>();
        builder.Services.Configure<BearerTokenOptions>(IdentityConstants.BearerScheme, options =>
            {
                options.BearerTokenExpiration = TimeSpan.FromMinutes(15);
                options.RefreshTokenExpiration = TimeSpan.FromDays(14);
            });
        builder.Services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder(
                IdentityConstants.BearerScheme)
                .RequireAuthenticatedUser()
                .Build();
        });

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

