using System.ComponentModel.DataAnnotations;

namespace RaceMind.Api.Authentication;

public sealed class CredentialsRequest
{
    [Required]
    [EmailAddress]
    [StringLength(254)]
    public string Email { get; init; } = string.Empty;

    [Required]
    [StringLength(4096)]
    [DataType(DataType.Password)]
    public string Password { get; init; } = string.Empty;
}
