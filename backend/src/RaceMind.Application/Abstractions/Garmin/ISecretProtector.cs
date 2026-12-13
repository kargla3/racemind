namespace RaceMind.Application.Abstractions.Garmin;

public interface ISecretProtector
{
    string Protect(string secret, string ownerId);

    string Unprotect(string protectedSecret, string ownerId);
}
