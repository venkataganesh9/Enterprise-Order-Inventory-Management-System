using Microsoft.AspNetCore.Identity;

namespace OrderInventory.Infrastructure.Identity;

/// <summary>Application user; extends the ASP.NET Identity user with a display name.</summary>
public class ApplicationUser : IdentityUser
{
    public string? FullName { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
