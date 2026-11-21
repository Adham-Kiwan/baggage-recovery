using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SkyBook.Web.Controllers;

/// <summary>Placeholder for the lost-bag workflow (Milestone 3: SB-09 / SB-11). Linked from the passenger nav.</summary>
[Authorize(Roles = "Passenger")]
public class LostBagsController : Controller
{
    public IActionResult Index() => View();
}
