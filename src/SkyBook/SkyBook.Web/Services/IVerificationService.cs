using BaggageRecovery.Contracts.Events.FromBagTrace;
using SkyBook.Web.Models.ViewModels;

namespace SkyBook.Web.Services;

/// <summary>SB-14: ownership questions from BagTrace and the passenger's answers.</summary>
public interface IVerificationService
{
    /// <summary>
    /// Called by the message handler: stores a new question + timeline row. Does NOT call SaveChanges
    /// (the inbox consumer commits it with the inbox record).
    /// </summary>
    Task<ReportMessageResult> ApplyRequestAsync(VerificationRequested message, CancellationToken ct = default);

    /// <summary>The passenger answers (once, only the newest question, only on an open report) → publishes VerificationAnswered.</summary>
    Task<ServiceResult> AnswerAsync(AnswerVerificationViewModel form, string userId, CancellationToken ct = default);
}
