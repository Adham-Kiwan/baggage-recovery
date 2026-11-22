using Microsoft.EntityFrameworkCore;
using SkyBook.Web.Data;
using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Repositories;

public class PaymentRepository(ApplicationDbContext db) : IPaymentRepository
{
    public Task<PaymentTransaction?> GetForUserAsync(string transactionId, string userId, CancellationToken ct = default) =>
        db.PaymentTransactions
            .Include(p => p.Quote)
            .Include(p => p.Report!).ThenInclude(r => r.Quotes)
            .Include(p => p.Report!).ThenInclude(r => r.CheckedBag)
            .Include(p => p.Report!).ThenInclude(r => r.User)
            .AsSplitQuery()
            .FirstOrDefaultAsync(p => p.TransactionId == transactionId && p.UserId == userId, ct);

    public Task<PaymentTransaction?> FindPendingAsync(int deliveryQuoteId, string userId, CancellationToken ct = default) =>
        db.PaymentTransactions
            .Where(p => p.DeliveryQuoteId == deliveryQuoteId && p.UserId == userId && p.Status == PaymentStatus.Pending)
            .OrderByDescending(p => p.CreatedAtUtc)
            .FirstOrDefaultAsync(ct);

    public void Add(PaymentTransaction transaction) => db.PaymentTransactions.Add(transaction);
}
