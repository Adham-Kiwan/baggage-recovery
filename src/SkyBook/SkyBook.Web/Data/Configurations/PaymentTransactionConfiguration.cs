using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SkyBook.Web.Models;
using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Data.Configurations;

public class PaymentTransactionConfiguration : IEntityTypeConfiguration<PaymentTransaction>
{
    public void Configure(EntityTypeBuilder<PaymentTransaction> e)
    {
        e.ToTable("PaymentTransactions", t => t.HasCheckConstraint("CK_PaymentTransactions_Amount", "[Amount] > 0"));
        e.Property(p => p.TransactionId).HasMaxLength(32).IsRequired();
        e.Property(p => p.Amount).HasPrecision(10, 2);
        e.Property(p => p.Currency).HasMaxLength(3).IsFixedLength().IsRequired();
        e.Property(p => p.Status).HasConversion<string>().HasMaxLength(16);
        e.Property(p => p.DeliveryAddress).HasMaxLength(300).IsRequired();
        e.Property(p => p.ContactPhone).HasMaxLength(20).IsRequired();
        e.Property(p => p.CardLast4).HasMaxLength(4).IsFixedLength(); // never more than 4 digits of the card
        e.Property(p => p.CardBrand).HasMaxLength(20);
        e.Property(p => p.FailureReason).HasMaxLength(200);
        e.Property(p => p.CreatedAtUtc).HasConversion<UtcDateTimeConverter>();
        e.Property(p => p.CompletedAtUtc).HasConversion<UtcDateTimeConverter>();
        e.Property(p => p.RowVersion).IsRowVersion();

        e.HasIndex(p => p.TransactionId).IsUnique();
        e.HasIndex(p => new { p.UserId, p.CreatedAtUtc });

        // Idempotency safety net: at most ONE successful payment per report, whatever happens in the code above it.
        e.HasIndex(p => p.ReportId).IsUnique()
            .HasDatabaseName("IX_PaymentTransactions_ReportId_Succeeded")
            .HasFilter("[Status] = 'Succeeded'");

        e.HasOne(p => p.Report).WithMany(r => r.Payments)
            .HasForeignKey(p => p.ReportId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(p => p.Quote).WithMany()
            .HasForeignKey(p => p.DeliveryQuoteId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
