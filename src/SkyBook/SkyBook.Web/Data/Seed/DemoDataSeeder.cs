using BaggageRecovery.Contracts;
using BaggageRecovery.Contracts.Events.FromSkyBook;
using BaggageRecovery.Messaging;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SkyBook.Web.Models;
using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Data.Seed;

/// <summary>
/// Development-only demo data, exactly as agreed with BagTrace in docs/demo-data.md (SH-11).
/// Idempotent: every step first checks a business key (flight number, email, booking reference, tag),
/// so restarting the app never creates duplicates. Seeded bags publish BagCheckedIn through the outbox,
/// which is how BagTrace's manifest learns about them (no shared database, no BagTrace-side copy).
/// </summary>
public class DemoDataSeeder(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    IOutbox outbox,
    IConfiguration config,
    ILogger<DemoDataSeeder> logger)
{
    public const string DemoBookingReference = "SKB-DEMO01";

    private sealed record FlightSeed(string Number, string Origin, string Destination, int DayOffset, int Hour, int Minute, int DurationMinutes, int Capacity);
    private sealed record BagSeed(string Tag, BagType Type, string Color, decimal WeightKg, string Description);

    // docs/demo-data.md → "Flights". DayOffset is relative to the first run (D).
    private static readonly FlightSeed[] Flights =
    [
        new("SB101", "BEY", "LHR", -2,  8,  0, 300, 180), // already flown: carried the demo passenger's bags
        new("SB102", "LHR", "BEY",  1, 14,  0, 285, 180),
        new("SB103", "BEY", "CDG",  2,  9, 30, 270, 160),
        new("SB104", "CDG", "BEY",  3, 16,  0, 255, 160),
        new("SB105", "BEY", "DXB",  1, 22,  0, 195, 200),
        new("SB106", "DXB", "BEY",  4,  7,  0, 210, 200),
        new("SB107", "BEY", "IST",  2, 12,  0, 120, 150),
        new("SB108", "IST", "BEY",  5, 18, 30, 120, 150),
        new("SB109", "BEY", "FRA",  3,  6, 45, 270,   4), // tiny capacity to demo "flight full"
        new("SB110", "FRA", "BEY",  6, 13, 15, 255, 170),
    ];

    // docs/demo-data.md → "Demo booking and bags". Reserved tag range SB100000–SB199999.
    private static readonly BagSeed[] Bags =
    [
        new("SB100001", BagType.Suitcase, "Black", 23.0m, "Samsonite hard-shell, red ribbon on the handle"),
        new("SB100002", BagType.Backpack, "Grey", 8.5m, "North Face backpack, laptop sleeve"),
    ];

    public async Task SeedAsync(CancellationToken ct = default)
    {
        await SeedFlightsAsync(ct);
        var passenger = await SeedPassengerAsync();
        if (passenger is null) return;
        await SeedBookingAndBagsAsync(passenger, ct);
    }

    private async Task SeedFlightsAsync(CancellationToken ct)
    {
        var today = DateTime.UtcNow.Date;
        var existing = await db.Flights.Select(f => f.FlightNumber).Distinct().ToListAsync(ct);
        var added = 0;
        foreach (var s in Flights.Where(s => !existing.Contains(s.Number)))
        {
            var departure = DateTime.SpecifyKind(today.AddDays(s.DayOffset).AddHours(s.Hour).AddMinutes(s.Minute), DateTimeKind.Utc);
            db.Flights.Add(new Flight
            {
                FlightNumber = s.Number,
                Origin = s.Origin,
                Destination = s.Destination,
                DepartureUtc = departure,
                ArrivalUtc = departure.AddMinutes(s.DurationMinutes),
                Capacity = s.Capacity
            });
            added++;
        }
        if (added == 0) return;
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Demo seed: {Count} flights added", added);
    }

    private async Task<ApplicationUser?> SeedPassengerAsync()
    {
        var email = config["Seed:DemoPassengerEmail"];
        var password = config["Seed:DemoPassengerPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogInformation("Demo seed: no Seed:DemoPassengerEmail/Password configured, skipping the demo passenger");
            return null;
        }

        var user = await userManager.FindByEmailAsync(email);
        if (user is not null) return user;

        user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = "Lina Haddad",
            PhoneNumber = "+961 70 123 456"
        };
        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            logger.LogError("Demo passenger seed failed: {Errors}", string.Join("; ", result.Errors.Select(e => e.Description)));
            return null;
        }
        await userManager.AddToRoleAsync(user, "Passenger");
        logger.LogInformation("Demo seed: passenger {Email} created", email);
        return user;
    }

    private async Task SeedBookingAndBagsAsync(ApplicationUser passenger, CancellationToken ct)
    {
        var booking = await db.Bookings.Include(b => b.Bags).Include(b => b.Flight)
            .FirstOrDefaultAsync(b => b.Reference == DemoBookingReference, ct);
        if (booking is null)
        {
            var flight = await db.Flights.Where(f => f.FlightNumber == "SB101").OrderBy(f => f.DepartureUtc).FirstOrDefaultAsync(ct);
            if (flight is null) return;
            booking = new Booking
            {
                Reference = DemoBookingReference,
                UserId = passenger.Id,
                Flight = flight,
                SeatNumber = "12A",
                Status = BookingStatus.Confirmed,
                BookedAtUtc = flight.DepartureUtc.AddDays(-7)
            };
            db.Bookings.Add(booking);
        }

        var seedTags = Bags.Select(s => s.Tag).ToArray();
        var existingTags = await db.CheckedBags.Where(b => seedTags.Contains(b.TagNumber))
            .Select(b => b.TagNumber).ToListAsync(ct);
        var flightInfo = booking.Flight!;
        foreach (var s in Bags.Where(s => !existingTags.Contains(s.Tag)))
        {
            var bag = new CheckedBag
            {
                Id = Guid.NewGuid(),
                Booking = booking,
                TagNumber = s.Tag,
                BagType = s.Type,
                Color = s.Color,
                WeightKg = s.WeightKg,
                Description = s.Description,
                CheckedInAtUtc = flightInfo.DepartureUtc.AddHours(-2)
            };
            db.CheckedBags.Add(bag);

            // Same message a real check-in sends, committed in the same SaveChanges as the bag.
            outbox.Add(new BagCheckedIn
            {
                CorrelationId = bag.Id,
                BagId = bag.Id,
                TagNumber = bag.TagNumber,
                PassengerName = passenger.FullName,
                FlightNumber = flightInfo.FlightNumber,
                Origin = flightInfo.Origin,
                Destination = flightInfo.Destination,
                DepartureUtc = flightInfo.DepartureUtc,
                BagType = bag.BagType,
                Color = bag.Color,
                WeightKg = bag.WeightKg
            });
            logger.LogInformation("Demo seed: bag {TagNumber} checked in on {Reference}", s.Tag, DemoBookingReference);
        }

        await db.SaveChangesAsync(ct);
    }
}
