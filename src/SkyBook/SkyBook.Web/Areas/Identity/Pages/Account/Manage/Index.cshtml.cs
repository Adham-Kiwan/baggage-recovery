// Scaffolded from the ASP.NET Core Identity UI "Manage/Index" (profile) page.
// SkyBook adds the FullName field and makes the phone number required.
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SkyBook.Web.Models;

namespace SkyBook.Web.Areas.Identity.Pages.Account.Manage;

public class IndexModel(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager) : PageModel
{
    public string Username { get; set; } = "";

    [TempData]
    public string? StatusMessage { get; set; }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required, StringLength(100, MinimumLength = 2)]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = "";

        [Required, Phone, StringLength(20, MinimumLength = 6)]
        [RegularExpression(@"^\+?[0-9 ()-]{6,20}$", ErrorMessage = "Use digits, spaces, dashes and an optional leading +.")]
        [Display(Name = "Phone number")]
        public string PhoneNumber { get; set; } = "";
    }

    private void Load(ApplicationUser user)
    {
        Username = user.UserName ?? "";
        Input = new InputModel { FullName = user.FullName, PhoneNumber = user.PhoneNumber ?? "" };
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return NotFound("Unable to load your account.");
        Load(user);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return NotFound("Unable to load your account.");

        if (!ModelState.IsValid)
        {
            Username = user.UserName ?? "";
            return Page();
        }

        user.FullName = Input.FullName.Trim();
        user.PhoneNumber = Input.PhoneNumber.Trim();
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            StatusMessage = "Error: your profile could not be updated.";
            return RedirectToPage();
        }

        // Re-issue the cookie so the FullName claim (shown in the navbar) is refreshed.
        await signInManager.RefreshSignInAsync(user);
        StatusMessage = "Your profile has been updated.";
        return RedirectToPage();
    }
}
