using BaggageRecovery.Contracts.Events.Diagnostics;
using BaggageRecovery.Messaging;
using BaggageRecovery.Messaging.Rabbit;
using SkyBook.Web.Data;
using SkyBook.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace SkyBook.Web.Controllers;

/// <summary>Admin page showing the message log and outbox state; also sends test pings.</summary>
[Authorize(Roles = "Admin")]
public class DiagnosticsController(ApplicationDbContext db, IOutbox outbox, RabbitMqConnection rabbit) : Controller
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

    /// <summary>Starts the round-trip test: SkyBook -> BagTrace (PingRequested) -> SkyBook (PongReplied).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Ping()
    {
        var ping = new PingRequested { Text = $"Ping from SkyBook at {DateTime.UtcNow:HH:mm:ss} UTC" };
        outbox.Add(ping with { CorrelationId = ping.MessageId });
        await db.SaveChangesAsync(); // the outbox row is committed here; OutboxPublisherService sends it
        TempData["Message"] = $"Ping {ping.MessageId.ToString()[..8]} queued. Refresh in a few seconds to see the pong.";
        return RedirectToAction(nameof(Index));
    }
}
