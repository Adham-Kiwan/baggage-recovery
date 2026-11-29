using Microsoft.AspNetCore.Identity;

namespace BagTrace.Web.Models;

/// <summary>Identity user for BagTrace. Extend with profile fields as needed.</summary>
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = "";
    public bool IsActive { get; set; } = true;
}
