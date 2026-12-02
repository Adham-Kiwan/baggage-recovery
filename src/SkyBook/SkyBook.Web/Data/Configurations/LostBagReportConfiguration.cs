using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Data.Configurations;

public class LostBagReportConfiguration : IEntityTypeConfiguration<LostBagReport>
{
    public void Configure(EntityTypeBuilder<LostBagReport> e)
    {
        e.ToTable("LostBagReports");
        e.Property(r => r.Id).ValueGeneratedNever(); // we generate it: it's the ReportId in messages
        e.Property(r => r.BagType).HasConversion<string>().HasMaxLength(32);
        e.Property(r => r.Color).HasMaxLength(30).IsRequired();
        e.Property(r => r.Brand).HasMaxLength(50);
        e.Property(r => r.Description).HasMaxLength(1000).IsRequired();
        e.Property(r => r.LastSeenLocation).HasMaxLength(100);
        e.Property(r => r.ContactPhone).HasMaxLength(20).IsRequired();
        e.Property(r => r.Status).HasConversion<string>().HasMaxLength(32);
        e.Property(r => r.CreatedAtUtc).HasConversion<UtcDateTimeConverter>();
        e.Property(r => r.UpdatedAtUtc).HasConversion<UtcDateTimeConverter>();
        e.Property(r => r.PaidAtUtc).HasConversion<UtcDateTimeConverter>();
        e.Property(r => r.DeliveryAddress).HasMaxLength(300);
        e.Property(r => r.CollectionMethod).HasConversion<string>().HasMaxLength(32);
        e.Property(r => r.CollectionChosenAtUtc).HasConversion<UtcDateTimeConverter>();
        e.Property(r => r.ReceiptConfirmedAtUtc).HasConversion<UtcDateTimeConverter>();
        e.Property(r => r.DeliveryProblemReportedAtUtc).HasConversion<UtcDateTimeConverter>();
        e.Property(r => r.DeliveryProblemDescription).HasMaxLength(500);
        e.Property(r => r.Resolution).HasConversion<string>().HasMaxLength(32);
        e.Property(r => r.ResolutionNote).HasMaxLength(1000);
        e.Property(r => r.ClosedAtUtc).HasConversion<UtcDateTimeConverter>();
        e.Property(r => r.RowVersion).IsRowVersion();

        e.HasOne(r => r.CheckedBag).WithMany()
            .HasForeignKey(r => r.CheckedBagId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(r => r.User).WithMany()
            .HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);

        // "My lost bags" lists by user.
        e.HasIndex(r => new { r.UserId, r.CreatedAtUtc });

        // Safety net for the rule "one OPEN report per bag" (the service checks it first with a friendly message).
        // Filtered: a closed/rejected/cancelled report doesn't block a new one for the same bag.
        e.HasIndex(r => r.CheckedBagId).IsUnique()
            .HasDatabaseName("IX_LostBagReports_CheckedBagId_Open")
            .HasFilter("[Status] <> 'Closed' AND [Status] <> 'Rejected' AND [Status] <> 'Cancelled'");
    }
}
