using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Data.Configurations;

public class DeliveryUpdateConfiguration : IEntityTypeConfiguration<DeliveryUpdate>
{
    public void Configure(EntityTypeBuilder<DeliveryUpdate> e)
    {
        e.ToTable("DeliveryUpdates");
        e.Property(d => d.Status).HasConversion<string>().HasMaxLength(16);
        e.Property(d => d.CourierName).HasMaxLength(100);
        e.Property(d => d.Note).HasMaxLength(500);
        e.Property(d => d.OccurredAtUtc).HasConversion<UtcDateTimeConverter>();
        e.HasIndex(d => new { d.ReportId, d.OccurredAtUtc });

        e.HasOne(d => d.Report).WithMany(r => r.DeliveryUpdates)
            .HasForeignKey(d => d.ReportId).OnDelete(DeleteBehavior.Cascade);
    }
}
