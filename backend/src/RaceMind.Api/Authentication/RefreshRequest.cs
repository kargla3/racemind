using System.ComponentModel.DataAnnotations;

namespace RaceMind.Api.Authentication;

public sealed class RefreshRequest
{
    [Required]
    public string RefreshToken { get; init; } = string.Empty;
}
