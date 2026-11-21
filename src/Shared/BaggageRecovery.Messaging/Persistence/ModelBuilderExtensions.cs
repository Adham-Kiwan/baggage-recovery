using Microsoft.EntityFrameworkCore;

namespace BaggageRecovery.Messaging.Persistence;

public static class ModelBuilderExtensions
{
    /// <summary>Call from OnModelCreating to map the Outbox, Inbox and MessageLog tables.</summary>
    public static ModelBuilder ApplyMessagingEntities(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OutboxMessage>(e =>
        {
            e.ToTable("OutboxMessages");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.MessageType).HasMaxLength(128);
            e.Property(x => x.Exchange).HasMaxLength(128);
            e.Property(x => x.RoutingKey).HasMaxLength(128);
            e.Property(x => x.LastError).HasMaxLength(2000);
            e.HasIndex(x => new { x.PublishedAtUtc, x.OccurredAtUtc });
        });

        modelBuilder.Entity<InboxMessage>(e =>
        {
            e.ToTable("InboxMessages");
            e.HasKey(x => x.MessageId);
            e.Property(x => x.MessageId).ValueGeneratedNever();
            e.Property(x => x.MessageType).HasMaxLength(128);
        });

        modelBuilder.Entity<MessageLog>(e =>
        {
            e.ToTable("MessageLogs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Direction).HasConversion<string>().HasMaxLength(32);
            e.Property(x => x.MessageType).HasMaxLength(128);
            e.Property(x => x.RoutingKey).HasMaxLength(128);
            e.Property(x => x.Details).HasMaxLength(2000);
            e.HasIndex(x => x.TimestampUtc);
        });

        return modelBuilder;
    }
}
