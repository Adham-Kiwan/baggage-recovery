using Microsoft.EntityFrameworkCore;

namespace BaggageRecovery.Messaging.Persistence;

/// <summary>Implemented by each app's DbContext so the messaging library can use its tables.</summary>
public interface IMessagingDbContext
{
    DbSet<OutboxMessage> OutboxMessages { get; }
    DbSet<InboxMessage> InboxMessages { get; }
    DbSet<MessageLog> MessageLogs { get; }
}
