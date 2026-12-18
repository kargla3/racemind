using Microsoft.AspNetCore.Identity;

namespace RaceMind.Infrastructure.Authentication;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public bool? GarminInitialImportPending { get; set; }
}
