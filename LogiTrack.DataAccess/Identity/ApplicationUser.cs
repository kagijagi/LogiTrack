using Microsoft.AspNetCore.Identity;

namespace LogiTrack.DataAccess.Identity;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public required string Name { get; set; }
}
