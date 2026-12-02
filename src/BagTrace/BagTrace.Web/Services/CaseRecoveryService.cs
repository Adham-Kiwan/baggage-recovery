using System.Data;
using BaggageRecovery.Contracts;
using BaggageRecovery.Contracts.Events.FromBagTrace;
using BaggageRecovery.Contracts.Events.FromSkyBook;
using BaggageRecovery.Messaging;
using BagTrace.Web.Data;
using BagTrace.Web.Hubs;
using BagTrace.Web.Models.Entities;
using BagTrace.Web.Models.ViewModels;
using BagTrace.Web.Repositories;

namespace BagTrace.Web.Services;

public sealed partial class CaseRecoveryService(ICaseRepository cases, ICaseRecoveryRepository recovery,
    IMatchingService matching, IUnitOfWork work, IOutbox outbox, IStaffCaseUpdates updates,
    ILogger<CaseRecoveryService> logger) : ICaseRecoveryService
{
    public async Task<CaseRecoveryDetails> ReadAsync(LostCase item, CancellationToken ct)
    {
        var decisions = await recovery.MatchesAsync(item.Id, ct);
        var active = decisions.SingleOrDefault(x => x.Decision == MatchDecision.Accepted);
        var canSelect = CanSelect(item.Status) && active is null;
        var ranked = canSelect ? await matching.RankAsync(item, decisions, ct) : [];
        var rounds = await recovery.RoundsAsync(item.Id, ct);
        var quotes = await recovery.QuotesAsync(item.Id, ct);
        var delivery = await recovery.DeliveryAsync(item.Id, ct);
        return new CaseRecoveryDetails(active is null ? null : new SelectedBag(active.FoundBagId, active.Score, active.Reasons),
            ranked, rounds.Select(x => new VerificationRound(x.Id, x.Question, x.Answer, x.Status.ToString(),
                x.RequestedAtUtc, x.ReviewedBy)).ToList(),
            quotes.Select(x => new QuoteDetails(x.Id, x.Amount, x.Currency, x.EstimatedDeliveryUtc, x.ExpiresAtUtc)).ToList(),
            delivery is null ? null : new DeliveryDetails(delivery.Status.ToString(), delivery.Fee, delivery.Currency,
                delivery.CourierName, delivery.Address, delivery.ContactPhone, delivery.TransactionId,
                delivery.PaidAtUtc, delivery.EstimatedDeliveryUtc, delivery.DeliveredAtUtc),
            canSelect, CanQuote(item, quotes.FirstOrDefault(), DateTime.UtcNow),
            item.CollectionMethod is { } method
                ? new CollectionChoice(method, item.DeliveryAddress, item.DeliveryContactPhone, item.CollectionChosenAtUtc)
                : null,
            CanPreparePickup(item) && delivery is null,
            item.DeliveryProblem is { } problem ? new DeliveryProblem(problem, item.DeliveryProblemReportedAtUtc) : null);
    }

    public Task<CaseStatusResult> DecideAsync(Guid id, MatchForm form, string actor, CancellationToken ct) =>
        ChangeAsync(id, async (item, now) =>
        {
            if (!CanSelect(item.Status) || form.BagId is not { } bagId || form.Accept is not { } accept)
                return false;

            var decisions = await recovery.MatchesAsync(item.Id, ct);
            var active = decisions.SingleOrDefault(x => x.Decision == MatchDecision.Accepted);
            if (active is not null)
            {
                if (accept || active.FoundBagId != bagId)
                    return false;
                await ReleaseAsync(item, ct);
                SetStatus(item, LostReportStatus.Searching, now, actor, "Candidate released");
                return true;
            }

            var prior = decisions.SingleOrDefault(x => x.FoundBagId == bagId);
            if (prior is not null && prior.Decision != MatchDecision.Released)
                return false;
            var bag = await recovery.LockBagAsync(bagId, ct);
            if (bag is not { Status: FoundBagStatus.InStorage })
                return false;
            var candidate = matching.Score(item, bag);
            if (candidate.ConflictingTag || candidate.Score == 0)
                return false;

            var decision = prior ?? new MatchCandidate
            {
                Id = Guid.NewGuid(), LostCaseId = item.Id, FoundBagId = bagId, CreatedAtUtc = now
            };
            decision.Decision = accept ? MatchDecision.Accepted : MatchDecision.Rejected;
            decision.Score = candidate.Score;
            decision.Reasons = candidate.Reasons;
            if (prior is null)
                recovery.Add(decision);
            if (accept)
            {
                bag.Status = FoundBagStatus.Matched;
                SetStatus(item, LostReportStatus.PotentialMatch, now, actor, "Found bag selected for verification");
            }
            return true;
        }, ct);

    public Task<CaseStatusResult> AskAsync(Guid id, VerificationQuestionForm form, string actor, CancellationToken ct) =>
        ChangeAsync(id, async (item, now) =>
        {
            var question = form.Question.Trim();
            if (item.Status is not (LostReportStatus.PotentialMatch or LostReportStatus.AwaitingVerification) ||
                question.Length is < 2 or > 500 || await ActiveMatchAsync(item, ct) is not { } match)
                return false;

            var latest = (await recovery.RoundsAsync(item.Id, ct)).FirstOrDefault();
            if (latest?.Id != form.PreviousRoundId || latest is { Status: VerificationStatus.Pending, Answer: not null })
                return false;
            if (latest is { Status: VerificationStatus.Pending })
                latest.Status = VerificationStatus.Superseded;

            var round = new Verification
            {
                Id = Guid.NewGuid(), LostCaseId = item.Id, MatchCandidateId = match.Id,
                Question = question, RequestedAtUtc = now
            };
            recovery.Add(round);
            outbox.Add(new VerificationRequested
            {
                ReportId = id, CorrelationId = id, VerificationId = round.Id, Question = question, OccurredAtUtc = now
            });
            SetStatus(item, LostReportStatus.AwaitingVerification, now, actor, "Ownership question issued");
            return true;
        }, ct);

    public async Task AnswerAsync(VerificationAnswered message, CancellationToken ct)
    {
        var answer = message.Answer?.Trim();
        if (message.ReportId == Guid.Empty || message.VerificationId == Guid.Empty ||
            answer is not { Length: >= 2 and <= 500 })
            return;
        var item = await cases.FindForUpdateAsync(message.ReportId, ct);
        if (item?.Status != LostReportStatus.AwaitingVerification)
            return;

        var latest = (await recovery.RoundsAsync(item.Id, ct)).FirstOrDefault();
        if (latest is not { Status: VerificationStatus.Pending, Answer: null } ||
            latest.Id != message.VerificationId || message.OccurredAtUtc < latest.RequestedAtUtc)
            return;

        latest.Answer = answer;
        latest.AnsweredAtUtc = message.OccurredAtUtc;
        item.UpdatedAtUtc = DateTime.UtcNow;
        updates.ChangedAfterCommit();
    }

    public Task<CaseStatusResult> ReviewAsync(Guid id, VerificationReviewForm form, string actor, CancellationToken ct) =>
        ChangeAsync(id, async (item, now) =>
        {
            if (item.Status != LostReportStatus.AwaitingVerification || form.Approve is not { } approve)
                return false;

            var latest = (await recovery.RoundsAsync(item.Id, ct)).FirstOrDefault();
            var match = await ActiveMatchAsync(item, ct);
            if (latest is not { Status: VerificationStatus.Pending, Answer: not null } ||
                latest.Id != form.RoundId || match is null || latest.MatchCandidateId != match.Id)
                return false;

            latest.Status = approve ? VerificationStatus.Verified : VerificationStatus.Failed;
            latest.ReviewedAtUtc = now;
            latest.ReviewedBy = actor;
            if (!approve)
                await ReleaseAsync(item, ct);

            SetStatus(item, approve ? LostReportStatus.Verified : LostReportStatus.Searching, now, actor,
                approve ? "Ownership verified" : "Ownership answer rejected");
            return true;
        }, ct);

    public async Task ReleaseAsync(LostCase item, CancellationToken ct)
    {
        if (await ActiveMatchAsync(item, ct) is { } match)
        {
            if (await recovery.LockBagAsync(match.FoundBagId, ct) is { Status: FoundBagStatus.Matched } bag)
                bag.Status = FoundBagStatus.InStorage;
            match.Decision = MatchDecision.Released;
        }

        var latest = (await recovery.RoundsAsync(item.Id, ct)).FirstOrDefault();
        if (latest is { Status: VerificationStatus.Pending })
            latest.Status = VerificationStatus.Superseded;
    }

    private async Task<MatchCandidate?> ActiveMatchAsync(LostCase item, CancellationToken ct) =>
        (await recovery.MatchesAsync(item.Id, ct)).SingleOrDefault(x => x.Decision == MatchDecision.Accepted);

    private async Task<CaseStatusResult> ChangeAsync(Guid id, Func<LostCase, DateTime, Task<bool>> change, CancellationToken ct)
    {
        await using var transaction = await work.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var item = await cases.FindForUpdateAsync(id, ct);
        if (item is null)
            return CaseStatusResult.Missing;
        if (!await change(item, DateTime.UtcNow))
            return CaseStatusResult.InvalidTransition;

        updates.ChangedAfterCommit();
        await work.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return CaseStatusResult.Saved;
    }

    private void SetStatus(LostCase item, LostReportStatus status, DateTime now, string actor, string? note = null)
    {
        CaseService.RecordTransition(item, outbox, status, now, actor, note);
    }

    private static bool CanSelect(LostReportStatus status) =>
        status is LostReportStatus.Received or LostReportStatus.Searching or LostReportStatus.PotentialMatch;
}
