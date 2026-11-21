using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Data.Configurations;

public class CheckedBagConfiguration : IEntityTypeConfiguration<CheckedBag>
{
    public void Configure(EntityTypeBuilder<CheckedBag> e)
    {
        e.ToTable("CheckedBags");
        e.Property(b => b.Id).ValueGeneratedNever(); // we generate the Guid ourselves (it's also the BagId in messages)
        e.Property(b => b.TagNumber).HasMaxLength(8).IsFixedLength().IsRequired();
        e.HasIndex(b => b.TagNumber).IsUnique();
        e.Property(b => b.BagType).HasConversion<string>().HasMaxLength(32);
        e.Property(b => b.Color).HasMaxLength(30).IsRequired();
        e.Property(b => b.WeightKg).HasPrecision(4, 1);
        e.Property(b => b.Description).HasMaxLength(500);
        e.Property(b => b.CheckedInAtUtc).HasConversion<UtcDateTimeConverter>();

        e.HasOne(b => b.Booking).WithMany(bk => bk.Bags)
            .HasForeignKey(b => b.BookingId).OnDelete(DeleteBehavior.Restrict);
    }
}
