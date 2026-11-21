using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Data.Configurations;

public class FlightConfiguration : IEntityTypeConfiguration<Flight>
{
    public void Configure(EntityTypeBuilder<Flight> e)
    {
        e.ToTable("Flights");
        e.Property(f => f.FlightNumber).HasMaxLength(8).IsRequired();
        e.Property(f => f.Origin).HasMaxLength(3).IsFixedLength().IsRequired();
        e.Property(f => f.Destination).HasMaxLength(3).IsFixedLength().IsRequired();
        e.Property(f => f.DepartureUtc).HasConversion<UtcDateTimeConverter>();
        e.Property(f => f.ArrivalUtc).HasConversion<UtcDateTimeConverter>();

        // The same flight number can fly every day, but only once per departure time.
        e.HasIndex(f => new { f.FlightNumber, f.DepartureUtc }).IsUnique();
        // Speeds up the passenger search (route + date).
        e.HasIndex(f => new { f.Origin, f.Destination, f.DepartureUtc });

        e.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Flights_Capacity", "[Capacity] > 0");
            t.HasCheckConstraint("CK_Flights_ArrivalAfterDeparture", "[ArrivalUtc] > [DepartureUtc]");
        });
    }
}
