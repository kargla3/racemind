using System.ComponentModel.DataAnnotations;

namespace RaceMind.Api.Controllers;

public sealed class GarminConnectionRequest
{
    [Required]
    [StringLength(512)]
    public string ApiKey { get; set; } = string.Empty;
}
