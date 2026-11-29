using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace BagTrace.Web.Models.ViewModels;

public class StaffEditForm
{
    [Required, StringLength(200), Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";

    [Required, RegularExpression("Admin|Manager|Staff", ErrorMessage = "Choose an available role.")]
    public string Role { get; set; } = "";

    [BindNever]
    public bool IsCurrentUser { get; set; }
}

public class StaffCreateForm : StaffEditForm
{
    [Required, StringLength(128, MinimumLength = 8), DataType(DataType.Password), Display(Name = "Initial password")]
    public string Password { get; set; } = "";
}

public record StaffAccount(string Id, string FullName, string Email, string Role, bool IsActive);
