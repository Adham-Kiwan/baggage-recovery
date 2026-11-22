using SkyBook.Web.Models.ViewModels;

namespace SkyBook.Web.Services.Payments;

/// <summary>
/// SB-16: the FakePay flow. Report page → <see cref="StartAsync"/> (Pending transaction, amount from the quote) →
/// checkout page → <see cref="PayAsync"/> (charge once) → result page → back to the report.
/// Every method takes the user id: another passenger's report or transaction id is NotFound (→ 404).
/// </summary>
public interface IPaymentService
{
    /// <summary>Creates (or reuses) a Pending transaction for the latest payable quote. Returns its TransactionId.</summary>
    Task<ServiceResult<string>> StartAsync(DeliveryFormViewModel form, string userId, CancellationToken ct = default);

    Task<ServiceResult<FakePayCheckoutViewModel>> GetCheckoutAsync(string transactionId, string userId, CancellationToken ct = default);

    /// <summary>
    /// Charges the card ONCE. A transaction that is no longer Pending is not processed again (refresh / double submit);
    /// on success the transaction, the report (Paid + history) and the outbox message are saved in ONE SaveChanges.
    /// </summary>
    Task<ServiceResult> PayAsync(string transactionId, FakePayCardFormViewModel card, string userId, CancellationToken ct = default);

    Task<ServiceResult<FakePayResultViewModel>> GetResultAsync(string transactionId, string userId, CancellationToken ct = default);

    /// <summary>After a decline: a NEW Pending transaction for the same quote and address (if still payable).</summary>
    Task<ServiceResult<string>> RetryAsync(string transactionId, string userId, CancellationToken ct = default);
}
