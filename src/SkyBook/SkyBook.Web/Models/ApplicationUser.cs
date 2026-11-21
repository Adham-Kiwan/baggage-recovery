using Microsoft.AspNetCore.Identity;

namespace SkyBook.Web.Models;

/// <summary>Identity user for SkyBook. Extend with profile fields as needed.</summary>
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = "";
}
