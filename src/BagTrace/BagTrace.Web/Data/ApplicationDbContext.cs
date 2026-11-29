using BaggageRecovery.Messaging.Persistence;
using BagTrace.Web.Models;
using BagTrace.Web.Models.Entities;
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
    public DbSet<LostCase> LostCases => Set<LostCase>();
    public DbSet<PendingReportChange> PendingReportChanges => Set<PendingReportChange>();
    public DbSet<CaseStatusHistory> CaseStatusHistories => Set<CaseStatusHistory>();
    public DbSet<ExpectedBag> ExpectedBags => Set<ExpectedBag>();
    public DbSet<FoundBag> FoundBags => Set<FoundBag>();
    public DbSet<MatchCandidate> MatchCandidates => Set<MatchCandidate>();
    public DbSet<Verification> Verifications => Set<Verification>();
    public DbSet<Delivery> Deliveries => Set<Delivery>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyMessagingEntities();
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        builder.Entity<ApplicationUser>().Property(user => user.IsActive).HasDefaultValue(true);
    }
}
