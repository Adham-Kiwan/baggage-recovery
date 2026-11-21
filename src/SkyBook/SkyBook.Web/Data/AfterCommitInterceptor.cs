using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace SkyBook.Web.Data;

/// <summary>Queue work that must only happen once the current database transaction has really committed.</summary>
public interface IAfterCommitActions
{
    /// <summary>Runs <paramref name="action"/> right after the next successful commit; dropped if it rolls back.</summary>
    void Enqueue(Func<Task> action);
}

/// <summary>
/// SB-13: "push to the browser only AFTER the data is committed". The message handler runs inside the inbox consumer's
/// transaction and can't see the commit itself (the library does it). EF Core raises interceptor events for every
/// transaction on this DbContext, so this scoped interceptor (one per request / per consumed message) holds the queued
/// pushes and runs them in <see cref="TransactionCommittedAsync"/>. On rollback (handler threw → retry) they are dropped.
/// Result: the browser is never told about a status that isn't in the database, and a retried message never pushes twice
/// for the failed attempts. Trade-off: the push itself is best-effort; if it fails (or no tab is open) the DB is still
/// correct and the page shows the new status on the next load.
/// </summary>
public sealed class AfterCommitInterceptor(ILogger<AfterCommitInterceptor> logger) : DbTransactionInterceptor, IAfterCommitActions
{
    private readonly List<Func<Task>> _pending = [];

    public void Enqueue(Func<Task> action) => _pending.Add(action);

    public override async Task TransactionCommittedAsync(DbTransaction transaction, TransactionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        await RunPendingAsync();
        await base.TransactionCommittedAsync(transaction, eventData, cancellationToken);
    }

    public override void TransactionCommitted(DbTransaction transaction, TransactionEndEventData eventData)
    {
        RunPendingAsync().GetAwaiter().GetResult(); // the app only commits asynchronously; this keeps sync commits correct too
        base.TransactionCommitted(transaction, eventData);
    }

    public override Task TransactionRolledBackAsync(DbTransaction transaction, TransactionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        _pending.Clear();
        return base.TransactionRolledBackAsync(transaction, eventData, cancellationToken);
    }

    public override Task TransactionFailedAsync(DbTransaction transaction, TransactionErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        _pending.Clear();
        return base.TransactionFailedAsync(transaction, eventData, cancellationToken);
    }

    private async Task RunPendingAsync()
    {
        if (_pending.Count == 0) return;
        var actions = _pending.ToList();
        _pending.Clear();
        foreach (var action in actions)
        {
            try { await action(); }
            catch (Exception ex)
            {
                // Never let a failed push affect the (already committed) business change.
                logger.LogWarning(ex, "An after-commit action failed");
            }
        }
    }
}
