using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Data.Configurations;

public class ReportStatusHistoryConfiguration : IEntityTypeConfiguration<ReportStatusHistory>
{
    public void Configure(EntityTypeBuilder<ReportStatusHistory> e)
    {
        e.ToTable("ReportStatusHistory");
        e.Property(h => h.Status).HasConversion<string>().HasMaxLength(32);
        e.Property(h => h.Source).HasConversion<string>().HasMaxLength(16);
        e.Property(h => h.Kind).HasConversion<string>().HasMaxLength(32); // widened in M4 for the new kinds
        e.Property(h => h.Note).HasMaxLength(1000);
        e.Property(h => h.ChangedBy).HasMaxLength(100);
        e.Property(h => h.ChangedAtUtc).HasConversion<UtcDateTimeConverter>();

        // History belongs to its report (cascade is fine: reports are never deleted in the app anyway).
        e.HasOne(h => h.Report).WithMany(r => r.History)
            .HasForeignKey(h => h.ReportId).OnDelete(DeleteBehavior.Cascade);
        e.HasIndex(h => new { h.ReportId, h.ChangedAtUtc });
    }
}
