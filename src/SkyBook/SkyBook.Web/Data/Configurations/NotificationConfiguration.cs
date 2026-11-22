using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SkyBook.Web.Models;
using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Data.Configurations;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> e)
    {
        e.ToTable("Notifications");
        e.Property(n => n.Title).HasMaxLength(100).IsRequired();
        e.Property(n => n.Message).HasMaxLength(500).IsRequired();
        e.Property(n => n.CreatedAtUtc).HasConversion<UtcDateTimeConverter>();
        e.Property(n => n.ReadAtUtc).HasConversion<UtcDateTimeConverter>();
        e.Ignore(n => n.IsRead);

        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Cascade);
        e.HasOne(n => n.Report).WithMany().HasForeignKey(n => n.ReportId).OnDelete(DeleteBehavior.Restrict);

        // The page lists by user, newest first; the bell counts a user's unread ones.
        e.HasIndex(n => new { n.UserId, n.CreatedAtUtc });
        e.HasIndex(n => new { n.UserId, n.ReadAtUtc });
    }
}
