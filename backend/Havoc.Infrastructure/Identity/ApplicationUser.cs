using Microsoft.AspNetCore.Identity;

namespace Havoc.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    // Profession chosen by the user (e.g., "Driving School", "Lecturer")
    public string? Profession { get; set; }
    
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
}
