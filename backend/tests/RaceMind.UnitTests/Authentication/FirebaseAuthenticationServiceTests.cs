using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using RaceMind.Application.Abstractions.Authentication;
using RaceMind.Infrastructure.Authentication;
using Xunit;

namespace RaceMind.UnitTests.Authentication;

public sealed class FirebaseAuthenticationServiceTests
{
    [Theory]
    [InlineData(true, "accounts:signUp")]
    [InlineData(false, "accounts:signInWithPassword")]
    public async Task AuthenticateAsync_ValidCredentials_ReturnsFirebaseTokens(bool register, string operation)
    {
        using HttpClient client = CreateClient(async (request, cancellationToken) =>
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal($"https://example.test/v1/{operation}?key=test", request.RequestUri?.AbsoluteUri);
            Assert.NotNull(request.Content);
            using Stream content = await request.Content.ReadAsStreamAsync(cancellationToken);
            using JsonDocument document = await JsonDocument.ParseAsync(content, cancellationToken: cancellationToken);
            Assert.Equal("runner@example.test", document.RootElement.GetProperty("email").GetString());
            Assert.Equal("test password", document.RootElement.GetProperty("password").GetString());
            Assert.True(document.RootElement.GetProperty("returnSecureToken").GetBoolean());
            return CreateResponse(
                HttpStatusCode.OK, """{"idToken":"id","refreshToken":"refresh","expiresIn":"3600"}""");
        });
        IAuthenticationService service = new FirebaseAuthenticationService(client, "test", TimeProvider.System);

        AuthenticationTokens tokens = await AuthenticateAsync(service, register, CancellationToken.None);

        Assert.Equal(new AuthenticationTokens("id", "refresh", 3600), tokens);
    }

    [Theory]
    [InlineData(true, "EMAIL_EXISTS", AuthenticationFailure.EmailAlreadyRegistered)]
    [InlineData(true, "INVALID_EMAIL", AuthenticationFailure.InvalidEmail)]
    [InlineData(true, "WEAK_PASSWORD : details", AuthenticationFailure.RejectedPassword)]
    [InlineData(true, "PASSWORD_DOES_NOT_MEET_REQUIREMENTS", AuthenticationFailure.RejectedPassword)]
    [InlineData(false, "EMAIL_NOT_FOUND", AuthenticationFailure.InvalidCredentials)]
    [InlineData(false, "INVALID_PASSWORD", AuthenticationFailure.InvalidCredentials)]
    [InlineData(false, "INVALID_LOGIN_CREDENTIALS", AuthenticationFailure.InvalidCredentials)]
    [InlineData(false, "USER_DISABLED", AuthenticationFailure.InvalidCredentials)]
    [InlineData(false, "TOO_MANY_ATTEMPTS_TRY_LATER", AuthenticationFailure.RateLimited)]
    [InlineData(false, "OPERATION_NOT_ALLOWED", AuthenticationFailure.ProviderUnavailable)]
    [InlineData(false, "UNKNOWN_ERROR", AuthenticationFailure.InvalidProviderResponse)]
    public async Task AuthenticateAsync_FirebaseRejectsRequest_MapsError(
        bool register, string code, AuthenticationFailure expectedFailure)
    {
        string body = JsonSerializer.Serialize(new { error = new { message = code } });
        using HttpClient client = CreateClient((_, _) => Task.FromResult(CreateResponse(HttpStatusCode.BadRequest, body)));
        IAuthenticationService service = new FirebaseAuthenticationService(client, "test", TimeProvider.System);

        AuthenticationServiceException exception = await Assert.ThrowsAsync<AuthenticationServiceException>(
            () => AuthenticateAsync(service, register, CancellationToken.None));

        Assert.Equal(expectedFailure, exception.Failure);
        Assert.DoesNotContain(code, exception.Message);
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable, "unavailable", AuthenticationFailure.ProviderUnavailable)]
    [InlineData(HttpStatusCode.OK, """{"idToken":"id"}""", AuthenticationFailure.InvalidProviderResponse)]
    [InlineData(HttpStatusCode.OK, "invalid JSON", AuthenticationFailure.InvalidProviderResponse)]
    public async Task LoginAsync_FirebaseReturnsUnusableResponse_MapsError(
        HttpStatusCode status, string body, AuthenticationFailure expectedFailure)
    {
        using HttpClient client = CreateClient((_, _) => Task.FromResult(CreateResponse(status, body)));
        IAuthenticationService service = new FirebaseAuthenticationService(client, "test", TimeProvider.System);

        AuthenticationServiceException exception = await Assert.ThrowsAsync<AuthenticationServiceException>(
            () => AuthenticateAsync(service, register: false, CancellationToken.None));

        Assert.Equal(expectedFailure, exception.Failure);
    }

    [Fact]
    public async Task LoginAsync_FirebaseReturnsRateLimit_PreservesRetryAfter()
    {
        using HttpClient client = CreateClient((_, _) =>
        {
            HttpResponseMessage response = CreateResponse(HttpStatusCode.TooManyRequests, "");
            response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(7));
            return Task.FromResult(response);
        });
        IAuthenticationService service = new FirebaseAuthenticationService(client, "test", TimeProvider.System);

        AuthenticationServiceException exception = await Assert.ThrowsAsync<AuthenticationServiceException>(
            () => AuthenticateAsync(service, register: false, CancellationToken.None));

        Assert.Equal(AuthenticationFailure.RateLimited, exception.Failure);
        Assert.Equal(TimeSpan.FromSeconds(7), exception.RetryAfter);
    }

    [Fact]
    public async Task LoginAsync_CallerCancels_PropagatesCancellation()
    {
        using var source = new CancellationTokenSource();
        using HttpClient client = CreateClient((_, cancellationToken) =>
        {
            source.Cancel();
            return Task.FromCanceled<HttpResponseMessage>(cancellationToken);
        });
        IAuthenticationService service = new FirebaseAuthenticationService(client, "test", TimeProvider.System);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => AuthenticateAsync(service, register: false, source.Token));
    }

    private static Task<AuthenticationTokens> AuthenticateAsync(
        IAuthenticationService service, bool register, CancellationToken cancellationToken)
        => register
            ? service.RegisterAsync("runner@example.test", "test password", cancellationToken)
            : service.LoginAsync("runner@example.test", "test password", cancellationToken);

    private static HttpResponseMessage CreateResponse(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static HttpClient CreateClient(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send)
        => new(new TestHttpMessageHandler(send)) { BaseAddress = new Uri("https://example.test/v1/") };

    private sealed class TestHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _send;

        public TestHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send)
        {
            _send = send;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) => _send(request, cancellationToken);
    }
}
