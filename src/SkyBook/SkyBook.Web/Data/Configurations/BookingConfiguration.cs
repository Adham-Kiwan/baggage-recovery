using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Data.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> e)
    {
        e.ToTable("Bookings");
        e.Property(b => b.Reference).HasMaxLength(12).IsRequired();
        e.HasIndex(b => b.Reference).IsUnique();
        e.Property(b => b.SeatNumber).HasMaxLength(4).IsRequired();
        e.Property(b => b.Status).HasConversion<string>().HasMaxLength(16);
        e.Property(b => b.BookedAtUtc).HasConversion<UtcDateTimeConverter>();

        // Restrict: a flight with bookings can't be deleted (the service shows a friendly error first).
        e.HasOne(b => b.Flight).WithMany(f => f.Bookings)
            .HasForeignKey(b => b.FlightId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(b => b.User).WithMany()
            .HasForeignKey(b => b.UserId).OnDelete(DeleteBehavior.Restrict);

        // Database-level safety nets for the business rules (the service checks them first):
        // one confirmed booking per passenger per flight, and one passenger per seat.
        // Filtered, so a cancelled booking doesn't block re-booking.
        e.HasIndex(b => new { b.FlightId, b.UserId }).IsUnique()
            .HasFilter("[Status] = 'Confirmed'");
        e.HasIndex(b => new { b.FlightId, b.SeatNumber }).IsUnique()
            .HasFilter("[Status] = 'Confirmed'");
    }
}
