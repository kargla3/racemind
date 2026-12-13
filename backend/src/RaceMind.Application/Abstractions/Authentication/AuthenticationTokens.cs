namespace RaceMind.Application.Abstractions.Authentication;

public sealed record AuthenticationTokens(string IdToken, string RefreshToken, int ExpiresIn);
