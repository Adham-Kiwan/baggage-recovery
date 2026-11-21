using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace SkyBook.Web.Data;

/// <summary>
/// Commits everything tracked in the current request in ONE SaveChanges: the business change made through
/// repositories AND the outbox rows added through IOutbox. That's what makes the outbox transactional.
/// Services depend on this instead of the DbContext, so they stay testable and free of EF details.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);

    /// <summary>Starts an explicit transaction (used when a rule needs read-then-write isolation, e.g. seat capacity).</summary>
    Task<IDbContextTransaction> BeginTransactionAsync(IsolationLevel isolationLevel, CancellationToken ct = default);
}

public class UnitOfWork(ApplicationDbContext db) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

    public Task<IDbContextTransaction> BeginTransactionAsync(IsolationLevel isolationLevel, CancellationToken ct = default)
        => db.Database.BeginTransactionAsync(isolationLevel, ct);
}
