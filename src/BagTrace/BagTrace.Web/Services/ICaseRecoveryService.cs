using BaggageRecovery.Contracts;
using BaggageRecovery.Contracts.Events.FromSkyBook;
using BagTrace.Web.Models.Entities;
using BagTrace.Web.Models.ViewModels;

namespace BagTrace.Web.Services;

public interface ICaseRecoveryService
{
    Task<CaseRecoveryDetails> ReadAsync(LostCase item, CancellationToken ct);
    Task<CaseStatusResult> DecideAsync(Guid id, MatchForm form, string actor, CancellationToken ct);
    Task<CaseStatusResult> AskAsync(Guid id, VerificationQuestionForm form, string actor, CancellationToken ct);
    Task<CaseStatusResult> ReviewAsync(Guid id, VerificationReviewForm form, string actor, CancellationToken ct);
    Task<CaseStatusResult> QuoteAsync(Guid id, DeliveryQuoteForm form, string actor, CancellationToken ct);
    Task<CaseStatusResult> FulfillAsync(Guid id, FulfillmentForm form, string actor, CancellationToken ct);
    Task AnswerAsync(VerificationAnswered message, CancellationToken ct);
    Task PayAsync(DeliveryPaymentCompleted message, CancellationToken ct);
    Task ChooseCollectionAsync(CollectionMethodChosen message, CancellationToken ct);
    Task<CaseStatusResult> CloseDeliveryAsync(Guid id, CloseDeliveryForm form, string actor, CancellationToken ct);
    Task ConfirmReceiptAsync(DeliveryReceiptConfirmed message, CancellationToken ct);
    Task ReportProblemAsync(DeliveryProblemReported message, CancellationToken ct);
    Task ReleaseAsync(LostCase item, CancellationToken ct);
}
