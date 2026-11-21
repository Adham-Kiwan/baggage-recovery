using System.Security.Claims;

namespace SkyBook.Web.Services.Identity;

public static class ClaimsPrincipalExtensions
{
    /// <summary>The display name for the navbar: FullName claim, falling back to the login name.</summary>
    public static string DisplayName(this ClaimsPrincipal user) =>
        user.FindFirstValue(AppClaimsPrincipalFactory.FullNameClaim) ?? user.Identity?.Name ?? "";
}
