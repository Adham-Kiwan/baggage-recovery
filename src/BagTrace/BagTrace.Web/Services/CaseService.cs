using System.Data;
using BaggageRecovery.Contracts;
using BaggageRecovery.Contracts.Events.FromBagTrace;
using BaggageRecovery.Messaging;
using BagTrace.Web.Data;
using BagTrace.Web.Hubs;
using BagTrace.Web.Models.Entities;
using BagTrace.Web.Models.ViewModels;
using BagTrace.Web.Repositories;

namespace BagTrace.Web.Services;

public class CaseService(ICaseRepository cases, IOutbox outbox, IUnitOfWork work, IStaffCaseUpdates updates, ICaseRecoveryService recovery) : ICaseService
{
    public Task<IReadOnlyList<CaseSummary>> SearchAsync(CaseSearch search, CancellationToken cancellationToken)
        => cases.SearchAsync(search, cancellationToken);

    public async Task<CaseDetails?> ReadAsync(Guid reportId, CancellationToken cancellationToken)
    {
        var item = await cases.ReadDetailsAsync(reportId, cancellationToken);
        if (item is null)
            return null;

        var summary = new CaseSummary(item.ReportId, item.TagNumber, item.PassengerName, item.FlightNumber,
            item.Origin, item.Destination, item.Status, item.CreatedAtUtc);
        var history = item.StatusHistory.OrderBy(entry => entry.ChangedAtUtc).ThenBy(entry => entry.Status)
            .Select(entry => new CaseHistoryEntry(entry.Status, entry.ChangedAtUtc, entry.ChangedBy, entry.Note)).ToList();
        var onManifest = await cases.IsOnManifestAsync(item.TagNumber, cancellationToken);
        return new CaseDetails(summary, item.PassengerEmail, item.PassengerPhone, item.FlightDateUtc, item.BagType,
            item.Color, item.Brand, item.Description, item.LastSeenLocation, item.ClosedAtUtc, onManifest, history,
            CaseRules.StaffTransitions(item.Status), await recovery.ReadAsync(item, cancellationToken));
    }

    public Task<StaffDashboard> ReadDashboardAsync(CancellationToken cancellationToken)
        => cases.ReadDashboardAsync(cancellationToken);

    public async Task<CaseStatusResult> ChangeStatusAsync(Guid reportId, CaseStatusForm form, string actor,
        CancellationToken cancellationToken)
    {
        await using var transaction = await work.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        var item = await cases.FindForUpdateAsync(reportId, cancellationToken);
        if (item is null)
            return CaseStatusResult.Missing;
        if (form.PreviousStatus != item.Status)
            return CaseStatusResult.Stale;
        if (form.Status is not { } target || !CaseRules.StaffTransitions(item.Status).Contains(target))
            return CaseStatusResult.InvalidTransition;

        var now = DateTime.UtcNow;
        var note = string.IsNullOrWhiteSpace(form.Note) ? null : form.Note.Trim();
        if (target is LostReportStatus.Searching or LostReportStatus.Rejected)
            await recovery.ReleaseAsync(item, cancellationToken);
        if (target == LostReportStatus.Rejected)
            item.ClosedAtUtc = now;
        RecordTransition(item, outbox, target, now, actor, note);
        updates.ChangedAfterCommit();
        await work.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CaseStatusResult.Saved;
    }

    internal static void RecordTransition(LostCase item, IOutbox? outbox, LostReportStatus target,
        DateTime now, string actor, string? note)
    {
        item.Status = target;
        item.UpdatedAtUtc = now;
        item.StatusHistory.Add(new CaseStatusHistory
        {
            Status = target, ChangedAtUtc = now, ChangedBy = actor, Note = note
        });
        outbox?.Add(new LostReportStatusChanged
        {
            ReportId = item.ReportId, CorrelationId = item.ReportId, NewStatus = target,
            OccurredAtUtc = now, ChangedBy = actor, Note = note
        });
    }
}
