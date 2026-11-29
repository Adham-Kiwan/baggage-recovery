using System.Data.Common;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace BagTrace.Web.Hubs;

public interface IStaffCaseUpdates
{
    void ChangedAfterCommit(bool newCase = false);
}

// Scoped alongside the DbContext. The shared inbox and MVC workflows commit their own transactions.
public sealed class StaffCaseUpdates(IHubContext<StaffHub> hub, ILogger<StaffCaseUpdates> logger)
    : DbTransactionInterceptor, IStaffCaseUpdates
{
    private bool changed;
    private bool newCase;

    public void ChangedAfterCommit(bool newCase = false)
    {
        changed = true;
        this.newCase |= newCase;
    }

    public override Task TransactionCommittedAsync(DbTransaction transaction, TransactionEndEventData eventData,
        CancellationToken cancellationToken = default) => PublishAsync();

    public override void TransactionCommitted(DbTransaction transaction, TransactionEndEventData eventData)
        => PublishAsync().GetAwaiter().GetResult();

    public override Task TransactionRolledBackAsync(DbTransaction transaction, TransactionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        Reset();
        return Task.CompletedTask;
    }

    public override void TransactionRolledBack(DbTransaction transaction, TransactionEndEventData eventData) => Reset();

    public override Task TransactionFailedAsync(DbTransaction transaction, TransactionErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        Reset();
        return Task.CompletedTask;
    }

    public override void TransactionFailed(DbTransaction transaction, TransactionErrorEventData eventData) => Reset();

    private async Task PublishAsync()
    {
        if (!changed)
            return;

        var showToast = newCase;
        Reset();
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
            // Clients re-fetch through authorized MVC actions. The signal carries no case or passenger data.
            await hub.Clients.All.SendAsync("CasesChanged", showToast, timeout.Token);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not refresh the staff dashboard after a case commit");
        }
    }

    private void Reset()
    {
        changed = false;
        newCase = false;
    }
}
