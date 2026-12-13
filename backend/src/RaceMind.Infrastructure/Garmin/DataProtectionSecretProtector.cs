using Microsoft.AspNetCore.DataProtection;
using RaceMind.Application.Abstractions.Garmin;

namespace RaceMind.Infrastructure.Garmin;

public sealed class DataProtectionSecretProtector : ISecretProtector
{
    private readonly IDataProtectionProvider _dataProtectionProvider;

    public DataProtectionSecretProtector(IDataProtectionProvider dataProtectionProvider)
    {
        _dataProtectionProvider = dataProtectionProvider;
    }

    public string Protect(string secret, string ownerId)
        => CreateProtector(ownerId).Protect(secret);

    public string Unprotect(string protectedSecret, string ownerId)
        => CreateProtector(ownerId).Unprotect(protectedSecret);

    private IDataProtector CreateProtector(string ownerId)
        => _dataProtectionProvider.CreateProtector("RaceMind.GarminApiKey", ownerId);
}
