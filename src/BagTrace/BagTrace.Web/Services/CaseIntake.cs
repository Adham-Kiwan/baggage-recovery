using BaggageRecovery.Contracts;
using BaggageRecovery.Contracts.Events.FromBagTrace;
using BaggageRecovery.Contracts.Events.FromSkyBook;
using BaggageRecovery.Messaging;
using BagTrace.Web.Hubs;
using BagTrace.Web.Models.Entities;
using BagTrace.Web.Repositories;

namespace BagTrace.Web.Services;

public class CaseIntake(ICaseRepository cases, IOutbox outbox, IStaffCaseUpdates updates, ILogger<CaseIntake> logger,
    ICaseRecoveryService recovery) : ICaseIntake
{
    public async Task ReceiveAsync(LostBagReported message, CancellationToken cancellationToken)
    {
        if (message.ReportId == Guid.Empty || string.IsNullOrWhiteSpace(message.TagNumber))
        {
            logger.LogWarning("Lost report message {MessageId} is missing a report ID or tag", message.MessageId);
            return;
        }

        if (await cases.FindForUpdateAsync(message.ReportId, cancellationToken) is not null)
            return;

        var pending = await cases.FindPendingAsync(message.ReportId, cancellationToken);
        var now = DateTime.UtcNow;
        var item = new LostCase
        {
            Id = Guid.NewGuid(), ReportId = message.ReportId, TagNumber = message.TagNumber.Trim().ToUpperInvariant(),
            PassengerName = message.PassengerName, PassengerEmail = message.PassengerEmail, PassengerPhone = message.PassengerPhone,
            FlightNumber = message.FlightNumber.Trim().ToUpperInvariant(), Origin = message.Origin, Destination = message.Destination,
            FlightDateUtc = message.FlightDateUtc, BagType = message.BagType, Color = message.Color, Brand = message.Brand,
            Description = message.Description, LastSeenLocation = message.LastSeenLocation,
            CreatedAtUtc = now, UpdatedAtUtc = now, ReportedAtUtc = message.OccurredAtUtc, PassengerDetailsAtUtc = message.OccurredAtUtc
        };

        var submittedAt = message.OccurredAtUtc > now ? now : message.OccurredAtUtc;
        RecordStatus(item, LostReportStatus.Submitted, submittedAt, "SkyBook passenger");

        var cancelledAt = pending?.CancelledAtUtc;
        var cancelled = cancelledAt >= message.OccurredAtUtc;
        if (pending?.EditedAtUtc is { } editedAt && editedAt > message.OccurredAtUtc && (!cancelled || editedAt <= cancelledAt))
        {
            ApplyEdit(item, pending.BagType, pending.Color, pending.Brand, pending.Description!,
                pending.LastSeenLocation, editedAt, now);
        }

        if (pending is not null)
            cases.RemovePending(pending);

        if (cancelled)
        {
            CloseAsCancelled(item, now, pending!.CancellationReason);
        }
        else
        {
            RecordStatus(item, LostReportStatus.Received, now, "BagTrace");
            outbox.Add(new LostReportStatusChanged
            {
                ReportId = item.ReportId, CorrelationId = item.ReportId, NewStatus = LostReportStatus.Received,
                OccurredAtUtc = now, ChangedBy = "BagTrace"
            });
        }

        cases.Add(item);
        updates.ChangedAfterCommit(newCase: !cancelled);
    }

    public async Task EditAsync(LostBagReportUpdated message, CancellationToken cancellationToken)
    {
        if (message.ReportId == Guid.Empty)
            return;

        var item = await cases.FindForUpdateAsync(message.ReportId, cancellationToken);
        if (item is not null)
        {
            if (!CaseRules.CanEdit(item.Status) || (item.PassengerDetailsAtUtc ?? item.ReportedAtUtc) >= message.OccurredAtUtc)
                return;

            ApplyEdit(item, message.BagType, message.Color, message.Brand, message.Description,
                message.LastSeenLocation, message.OccurredAtUtc, DateTime.UtcNow);
            updates.ChangedAfterCommit();
            return;
        }

        var pending = await GetOrAddPendingAsync(message.ReportId, cancellationToken);
        if (pending.EditedAtUtc >= message.OccurredAtUtc || pending.CancelledAtUtc < message.OccurredAtUtc)
            return;

        pending.EditedAtUtc = message.OccurredAtUtc;
        pending.BagType = message.BagType;
        pending.Color = message.Color;
        pending.Brand = message.Brand;
        pending.Description = message.Description;
        pending.LastSeenLocation = message.LastSeenLocation;
    }

    public async Task CancelAsync(LostBagReportCancelled message, CancellationToken cancellationToken)
    {
        if (message.ReportId == Guid.Empty)
            return;

        var item = await cases.FindForUpdateAsync(message.ReportId, cancellationToken);
        if (item is not null)
        {
            if (!CaseRules.CanAcceptCancellation(item.Status) || item.ReportedAtUtc > message.OccurredAtUtc)
                return;

            await recovery.ReleaseAsync(item, cancellationToken);
            CloseAsCancelled(item, DateTime.UtcNow, message.Reason);
            updates.ChangedAfterCommit();
            return;
        }

        var pending = await GetOrAddPendingAsync(message.ReportId, cancellationToken);
        if (pending.CancelledAtUtc >= message.OccurredAtUtc)
            return;

        pending.CancelledAtUtc = message.OccurredAtUtc;
        pending.CancellationReason = message.Reason;
    }

    private async Task<PendingReportChange> GetOrAddPendingAsync(Guid reportId, CancellationToken cancellationToken)
    {
        var pending = await cases.FindPendingAsync(reportId, cancellationToken);
        if (pending is not null)
            return pending;

        pending = new PendingReportChange { ReportId = reportId };
        cases.AddPending(pending);
        return pending;
    }

    private static void ApplyEdit(LostCase item, BagType bagType, string? color, string? brand, string description,
        string? lastSeenLocation, DateTime occurredAt, DateTime now)
    {
        item.BagType = bagType;
        item.Color = color;
        item.Brand = brand;
        item.Description = description;
        item.LastSeenLocation = lastSeenLocation;
        item.PassengerDetailsAtUtc = occurredAt;
        item.UpdatedAtUtc = now;
    }

    private static void CloseAsCancelled(LostCase item, DateTime now, string? reason)
    {
        RecordStatus(item, LostReportStatus.Cancelled, now, "SkyBook passenger", reason);
        item.ClosedAtUtc = now;
        item.Resolution = ReportResolution.CancelledByPassenger;
    }

    private static void RecordStatus(LostCase item, LostReportStatus status, DateTime now, string actor, string? note = null)
    {
        item.Status = status;
        item.UpdatedAtUtc = now;
        item.StatusHistory.Add(new CaseStatusHistory { Status = status, ChangedAtUtc = now, ChangedBy = actor, Note = note });
    }
}
