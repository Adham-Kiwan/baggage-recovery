using BagTrace.Web.Models.ViewModels;
using BagTrace.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BagTrace.Web.Controllers;

[Authorize(Roles = "Admin,Manager,Staff")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ManifestController(IManifestService manifest) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] ManifestSearch search, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
            search.Bags = await manifest.SearchAsync(search, cancellationToken);
        return View(search);
    }
}
