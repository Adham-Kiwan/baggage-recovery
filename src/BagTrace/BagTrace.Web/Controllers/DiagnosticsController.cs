using BaggageRecovery.Messaging.Rabbit;
using BagTrace.Web.Data;
using BagTrace.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BagTrace.Web.Controllers;

/// <summary>Admin page showing the message log and outbox state; also sends test pings.</summary>
[Authorize(Roles = "Admin")]
public class DiagnosticsController(ApplicationDbContext db, RabbitMqConnection rabbit) : Controller
{
    public async Task<IActionResult> Index()
    {
        var model = new DiagnosticsViewModel
        {
            RabbitConnected = rabbit.IsConnected,
            PendingOutbox = await db.OutboxMessages.CountAsync(m => m.PublishedAtUtc == null),
            Logs = await db.MessageLogs.OrderByDescending(l => l.Id).Take(50).ToListAsync()
        };
        return View(model);
    }
}
