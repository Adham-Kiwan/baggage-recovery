using BaggageRecovery.Messaging.Persistence;
using BagTrace.Web.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BagTrace.Web.Data;

/// <summary>
/// BagTrace's own database (BagTraceDb). Contains Identity tables, the app's domain tables,
/// and the Outbox / Inbox / MessageLog tables used by the messaging library.
/// </summary>
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options), IMessagingDbContext
{
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<MessageLog> MessageLogs => Set<MessageLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyMessagingEntities();
    }
}
