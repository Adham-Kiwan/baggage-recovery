using BaggageRecovery.Contracts.Events.FromBagTrace;
using BaggageRecovery.Contracts.Events.FromSkyBook;
using BaggageRecovery.Messaging;
using Microsoft.EntityFrameworkCore;
using SkyBook.Web.Data;
using SkyBook.Web.Data.Configurations;
using SkyBook.Web.Helpers;
using SkyBook.Web.Models.Entities;
using SkyBook.Web.Models.ViewModels;
using SkyBook.Web.Repositories;

namespace SkyBook.Web.Services;

public class VerificationService(
    ILostBagReportRepository reports,
    IUnitOfWork unitOfWork,
    IOutbox outbox,
    ILogger<VerificationService> logger) : IVerificationService
{
    public async Task<ReportMessageResult> ApplyRequestAsync(VerificationRequested message, CancellationToken ct = default)
    {
        var report = await reports.GetByIdAsync(message.ReportId, ct);
        if (report is null) return ReportMessageResult.Unknown();
        if (!LostReportRules.IsOpen(report.Status))
            return new ReportMessageResult(ReportMessageOutcome.ReportIsFinal, report.UserId, report.Status);

        var question = TextClean.CleanTo(message.Question, VerificationLimits.QuestionMaxLength);
        if (question is null || message.VerificationId == Guid.Empty)
            return new ReportMessageResult(ReportMessageOutcome.Invalid, report.UserId, report.Status, Detail: "empty question or VerificationId");

        // Same question re-sent with a new MessageId (the inbox only catches the same MessageId): store it once.
        if (await reports.VerificationExistsAsync(message.VerificationId, ct))
            return new ReportMessageResult(ReportMessageOutcome.AlreadyRecorded, report.UserId, report.Status);

        // No status change here: BagTrace owns the status and sends AwaitingVerification itself (LostReportStatusChanged).
        // The question form is driven by "is there an unanswered newest question", not by the status.
        var now = DateTime.UtcNow;
        var askedAt = TextClean.CapToNow(message.OccurredAtUtc, now);
        reports.AddVerification(new VerificationRequest
        {
            VerificationId = message.VerificationId,
            ReportId = report.Id,
            Question = question,
            AskedAtUtc = askedAt,
            MessageId = message.MessageId
        });
        reports.AddHistory(new ReportStatusHistory
        {
            ReportId = report.Id,
            Status = report.Status,
            Kind = HistoryEntryKind.VerificationRequested,
            Note = question,
            Source = HistorySource.BagTrace,
            ChangedAtUtc = askedAt,
            MessageId = message.MessageId
        });
        report.UpdatedAtUtc = now;

        return new ReportMessageResult(ReportMessageOutcome.Applied, report.UserId, report.Status, report.CheckedBag?.TagNumber,
            askedAt, report.Status, question);
    }

    public async Task<ServiceResult> AnswerAsync(AnswerVerificationViewModel form, string userId, CancellationToken ct = default)
    {
        // Ownership first: another passenger's report id (or a question of another report) is "not found" → 404.
        var report = await reports.GetForUserAsync(form.ReportId, userId, ct);
        var question = report?.Verifications.FirstOrDefault(v => v.VerificationId == form.VerificationId);
        if (report is null || question is null) return ServiceResult.NotFound();

        // Re-checked on POST: answered in another tab, replaced by a newer question, or the report was closed meanwhile.
        var reason = LostReportRules.WhyCannotAnswer(report.Status, question, report.Verifications);
        if (reason is not null) return ServiceResult.Fail(reason);

        var answer = form.Answer!.Trim();
        if (answer.Length < VerificationLimits.AnswerMinLength) return ServiceResult.Fail("Type your answer.");

        var now = DateTime.UtcNow;
        question.Answer = answer;
        question.AnsweredAtUtc = now;
        report.UpdatedAtUtc = now; // also bumps the report's RowVersion: a double submit from two tabs can't both win

        reports.AddHistory(new ReportStatusHistory
        {
            ReportId = report.Id,
            Status = report.Status,
            Kind = HistoryEntryKind.VerificationAnswered,
            Note = answer,
            ChangedBy = report.User?.FullName,
            Source = HistorySource.Passenger,
            ChangedAtUtc = now
        });

        // Transactional outbox: answer + timeline row + message are committed by ONE SaveChanges.
        outbox.Add(new VerificationAnswered
        {
            CorrelationId = report.Id,
            ReportId = report.Id,
            VerificationId = question.VerificationId,
            Answer = answer
        });

        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            logger.LogWarning(ex, "Report {ReportId} changed while the passenger was answering", report.Id);
            return ServiceResult.Fail("Your report was just updated. Please check the question and try again.");
        }

        logger.LogInformation("User {UserId} answered verification {VerificationId} of report {ReportId}",
            userId, question.VerificationId, report.Id);
        return ServiceResult.Ok();
    }
}
