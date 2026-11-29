using BagTrace.Web.Data;
using BagTrace.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace BagTrace.Web.Repositories;

public interface ICaseRecoveryRepository
{
    Task<List<MatchCandidate>> MatchesAsync(Guid caseId, CancellationToken ct);
    Task<List<Verification>> RoundsAsync(Guid caseId, CancellationToken ct);
    Task<List<DeliveryQuote>> QuotesAsync(Guid caseId, CancellationToken ct);
    Task<Delivery?> DeliveryAsync(Guid caseId, CancellationToken ct);
    Task<bool> PaymentExistsAsync(string transactionId, CancellationToken ct);
    Task<FoundBag?> LockBagAsync(Guid id, CancellationToken ct);
    Task<bool> HasMatchHistoryAsync(Guid bagId, CancellationToken ct);
    void Add(MatchCandidate match);
    void Add(Verification round);
    void Add(DeliveryQuote quote);
    void Add(Delivery delivery);
}

public sealed class CaseRecoveryRepository(ApplicationDbContext db) : ICaseRecoveryRepository
{
    public Task<List<MatchCandidate>> MatchesAsync(Guid caseId, CancellationToken ct) =>
        db.Set<MatchCandidate>().Where(x => x.LostCaseId == caseId).ToListAsync(ct);

    public Task<List<Verification>> RoundsAsync(Guid caseId, CancellationToken ct) =>
        db.Set<Verification>().Where(x => x.LostCaseId == caseId)
            .OrderByDescending(x => x.RequestedAtUtc).ThenByDescending(x => x.Id).ToListAsync(ct);

    public Task<List<DeliveryQuote>> QuotesAsync(Guid caseId, CancellationToken ct) =>
        db.Set<DeliveryQuote>().Where(x => x.LostCaseId == caseId)
            .OrderByDescending(x => x.IssuedAtUtc).ThenByDescending(x => x.Id).ToListAsync(ct);

    public Task<Delivery?> DeliveryAsync(Guid caseId, CancellationToken ct) =>
        db.Set<Delivery>().SingleOrDefaultAsync(x => x.LostCaseId == caseId, ct);

    public Task<bool> PaymentExistsAsync(string transactionId, CancellationToken ct) =>
        db.Set<Delivery>().AnyAsync(x => x.TransactionId == transactionId, ct);

    public Task<FoundBag?> LockBagAsync(Guid id, CancellationToken ct) =>
        db.FoundBags.FromSqlInterpolated($"SELECT * FROM [FoundBags] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {id}")
            .SingleOrDefaultAsync(ct);

    public Task<bool> HasMatchHistoryAsync(Guid bagId, CancellationToken ct) =>
        db.Set<MatchCandidate>().AnyAsync(x => x.FoundBagId == bagId, ct);

    public void Add(MatchCandidate match) => db.Add(match);
    public void Add(Verification round) => db.Add(round);
    public void Add(DeliveryQuote quote) => db.Add(quote);
    public void Add(Delivery delivery) => db.Add(delivery);
}
