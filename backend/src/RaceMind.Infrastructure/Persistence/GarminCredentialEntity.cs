using RaceMind.Infrastructure.Authentication;

namespace RaceMind.Infrastructure.Persistence;

public sealed class GarminCredentialEntity
{
    public Guid UserId { get; set; }

    public string EncryptedApiKey { get; set; } = string.Empty;

    public string CredentialVersion { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; set; }

    public ApplicationUser User { get; set; } = null!;
}
