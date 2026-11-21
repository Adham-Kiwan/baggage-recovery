using BaggageRecovery.Messaging.Persistence;
using SkyBook.Web.Models;
using SkyBook.Web.Models.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace SkyBook.Web.Data;

/// <summary>
/// SkyBook's own database (SkyBookDb). Contains Identity tables, the app's domain tables,
/// and the Outbox / Inbox / MessageLog tables used by the messaging library.
/// </summary>
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options), IMessagingDbContext
{
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<MessageLog> MessageLogs => Set<MessageLog>();

    public DbSet<Flight> Flights => Set<Flight>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<CheckedBag> CheckedBags => Set<CheckedBag>();
    public DbSet<LostBagReport> LostBagReports => Set<LostBagReport>();
    public DbSet<ReportStatusHistory> ReportStatusHistory => Set<ReportStatusHistory>();
    public DbSet<VerificationRequest> VerificationRequests => Set<VerificationRequest>();
    public DbSet<DeliveryQuote> DeliveryQuotes => Set<DeliveryQuote>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<DeliveryUpdate> DeliveryUpdates => Set<DeliveryUpdate>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyMessagingEntities();
        // Picks up every IEntityTypeConfiguration<T> in Data/Configurations (Flight, Booking, CheckedBag, LostBagReport, ReportStatusHistory).
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
