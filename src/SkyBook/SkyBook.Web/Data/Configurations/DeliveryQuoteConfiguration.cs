using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Data.Configurations;

public class DeliveryQuoteConfiguration : IEntityTypeConfiguration<DeliveryQuote>
{
    public void Configure(EntityTypeBuilder<DeliveryQuote> e)
    {
        e.ToTable("DeliveryQuotes", t => t.HasCheckConstraint("CK_DeliveryQuotes_Amount", "[Amount] > 0"));
        e.Property(q => q.Amount).HasPrecision(10, 2);
        e.Property(q => q.Currency).HasMaxLength(3).IsFixedLength().IsRequired();
        e.Property(q => q.EstimatedDeliveryUtc).HasConversion<UtcDateTimeConverter>();
        e.Property(q => q.ExpiresAtUtc).HasConversion<UtcDateTimeConverter>();
        e.Property(q => q.IssuedAtUtc).HasConversion<UtcDateTimeConverter>();

        e.HasIndex(q => q.QuoteId).IsUnique(); // a re-sent quote is stored once
        e.HasIndex(q => new { q.ReportId, q.IssuedAtUtc });

        e.HasOne(q => q.Report).WithMany(r => r.Quotes)
            .HasForeignKey(q => q.ReportId).OnDelete(DeleteBehavior.Cascade);
    }
}
