using BaggageRecovery.Contracts;
using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Repositories;

/// <summary>
/// EF queries for lost-bag reports and the rows that belong to a report (history, verification questions, quotes,
/// delivery updates). Payments and notifications have their own repositories.
/// </summary>
public interface ILostBagReportRepository
{
    /// <summary>All reports of one user, newest first, with bag + flight loaded (read-only).</summary>
    Task<List<LostBagReport>> ListForUserAsync(string userId, CancellationToken ct = default);

    /// <summary>The report only if it belongs to <paramref name="userId"/>, with bag, flight, history and verifications (tracked).</summary>
    Task<LostBagReport?> GetForUserAsync(Guid reportId, string userId, CancellationToken ct = default);

    /// <summary>Lookup by id regardless of owner. Only for message handlers (BagTrace refers to reports by id). Includes the bag (for its tag).</summary>
    Task<LostBagReport?> GetByIdAsync(Guid reportId, CancellationToken ct = default);

    /// <summary>The user's checked bag (with booking + flight), or null if it isn't theirs.</summary>
    Task<CheckedBag?> GetBagForUserAsync(Guid bagId, string userId, CancellationToken ct = default);

    /// <summary>All bags of the user's confirmed bookings, with booking + flight (for the "which bag?" dropdown).</summary>
    Task<List<CheckedBag>> ListBagsForUserAsync(string userId, CancellationToken ct = default);

    /// <summary>
    /// SB-25: for each bag, the report that decides what the passenger may do with it (see
    /// <see cref="Services.LostReportRules.MostRelevant"/>). Bags never reported are missing from the dictionary.
    /// </summary>
    Task<Dictionary<Guid, BagReportSummary>> GetReportSummariesForBagsAsync(IEnumerable<Guid> bagIds, CancellationToken ct = default);

    void Add(LostBagReport report);
    void AddHistory(ReportStatusHistory entry);

    // ---- SB-14: verification questions (children of the report) ----

    /// <summary>True if BagTrace's question with this id is already stored (a re-sent question isn't stored twice).</summary>
    Task<bool> VerificationExistsAsync(Guid verificationId, CancellationToken ct = default);

    void AddVerification(VerificationRequest verification);

    // ---- SB-15: delivery quotes ----

    /// <summary>True if BagTrace's quote with this id is already stored.</summary>
    Task<bool> QuoteExistsAsync(Guid quoteId, CancellationToken ct = default);

    void AddQuote(DeliveryQuote quote);

    // ---- SB-17: delivery progress ----

    void AddDeliveryUpdate(DeliveryUpdate update);
}

/// <summary>SB-25: the few report columns needed to decide which action a bag offers (no tracking, no children).</summary>
public sealed record BagReportSummary(Guid ReportId, Guid BagId, LostReportStatus Status, ReportResolution? Resolution, DateTime CreatedAtUtc);
