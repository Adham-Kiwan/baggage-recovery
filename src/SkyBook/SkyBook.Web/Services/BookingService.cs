using System.Data;
using System.Security.Cryptography;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SkyBook.Web.Data;
using SkyBook.Web.Models.Entities;
using SkyBook.Web.Models.ViewModels;
using SkyBook.Web.Repositories;

namespace SkyBook.Web.Services;

public class BookingService(
    IBookingRepository bookings,
    IFlightRepository flights,
    IUnitOfWork unitOfWork,
    ILogger<BookingService> logger) : IBookingService
{
    // No 0/O/1/I so references are easy to read out loud.
    private const string ReferenceAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public async Task<List<TripSummaryViewModel>> GetMyTripsAsync(string userId, CancellationToken ct = default)
    {
        var list = await bookings.ListForUserAsync(userId, ct);
        return list.Select(b => new TripSummaryViewModel
        {
            BookingId = b.Id,
            Reference = b.Reference,
            FlightNumber = b.Flight!.FlightNumber,
            Origin = b.Flight.Origin,
            Destination = b.Flight.Destination,
            DepartureUtc = b.Flight.DepartureUtc,
            ArrivalUtc = b.Flight.ArrivalUtc,
            SeatNumber = b.SeatNumber,
            Status = b.Status,
            BagCount = b.Bags.Count
        }).ToList();
    }

    public async Task<TripDetailsViewModel?> GetMyTripAsync(int bookingId, string userId, CancellationToken ct = default)
    {
        var b = await bookings.GetForUserAsync(bookingId, userId, ct);
        if (b is null) return null;

        var now = DateTime.UtcNow;
        var cancelBlocked = BookingRules.WhyCannotCancel(b, now);
        return new TripDetailsViewModel
        {
            BookingId = b.Id,
            Reference = b.Reference,
            FlightNumber = b.Flight!.FlightNumber,
            Origin = b.Flight.Origin,
            Destination = b.Flight.Destination,
            DepartureUtc = b.Flight.DepartureUtc,
            ArrivalUtc = b.Flight.ArrivalUtc,
            SeatNumber = b.SeatNumber,
            Status = b.Status,
            BagCount = b.Bags.Count,
            PassengerName = b.User?.FullName ?? "",
            BookedAtUtc = b.BookedAtUtc,
            Bags = b.Bags.Select(bag => new CheckedBagViewModel
            {
                TagNumber = bag.TagNumber,
                BagType = bag.BagType,
                Color = bag.Color,
                WeightKg = bag.WeightKg,
                Description = bag.Description,
                CheckedInAtUtc = bag.CheckedInAtUtc
            }).ToList(),
            CanCancel = cancelBlocked is null,
            CancelBlockedReason = b.Status == BookingStatus.Confirmed ? cancelBlocked : null,
            CanAddBags = BookingRules.WhyCannotAddBag(b, now) is null,
            BagsRemaining = Math.Max(0, BookingRules.MaxBagsPerBooking - b.Bags.Count),
            NewBag = new BagCheckInViewModel { BookingId = b.Id }
        };
    }

    public async Task<HashSet<int>> GetMyBookedFlightIdsAsync(string userId, CancellationToken ct = default)
    {
        var list = await bookings.ListForUserAsync(userId, ct);
        return list.Where(b => b.Status == BookingStatus.Confirmed).Select(b => b.FlightId).ToHashSet();
    }

    public async Task<ServiceResult<int>> BookAsync(int flightId, string userId, CancellationToken ct = default)
    {
        var flight = await flights.GetByIdAsync(flightId, ct);
        if (flight is null) return ServiceResult<int>.Fail("This flight doesn't exist.");
        if (flight.DepartureUtc <= DateTime.UtcNow) return ServiceResult<int>.Fail("This flight has already departed.");

        try
        {
            // SERIALIZABLE: the "count seats, then insert" sequence runs as if no one else were booking.
            // Without it, two passengers could both read "1 seat left" and both get it.
            // SQL Server holds range locks on the rows we read, so a competing booking waits (or is chosen as a deadlock victim).
            await using var tx = await unitOfWork.BeginTransactionAsync(IsolationLevel.Serializable, ct);

            if (await bookings.HasConfirmedBookingAsync(flightId, userId, ct))
                return ServiceResult<int>.Fail($"You already have a booking on flight {flight.FlightNumber}.");

            var takenSeats = await bookings.GetTakenSeatsAsync(flightId, ct);
            if (takenSeats.Count >= flight.Capacity)
                return ServiceResult<int>.Fail($"Sorry, flight {flight.FlightNumber} is full.");

            var seat = BookingRules.FirstFreeSeat(flight.Capacity, takenSeats)!;
            var booking = new Booking
            {
                Reference = await NewReferenceAsync(ct),
                UserId = userId,
                FlightId = flightId,
                SeatNumber = seat,
                Status = BookingStatus.Confirmed,
                BookedAtUtc = DateTime.UtcNow
            };
            bookings.Add(booking);
            await unitOfWork.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            logger.LogInformation("User {UserId} booked flight {FlightNumber} seat {Seat} ({Reference})",
                userId, flight.FlightNumber, seat, booking.Reference);
            return ServiceResult<int>.Ok(booking.Id);
        }
        catch (Exception ex) when (ex is DbUpdateException || ex is SqlException { Number: 1205 })
        {
            // Unique index (same passenger/seat twice) or deadlock victim: another booking won the race.
            logger.LogWarning(ex, "Booking of flight {FlightId} by {UserId} lost a concurrency race", flightId, userId);
            return ServiceResult<int>.Fail("Someone booked at the same moment. Please try again.");
        }
    }

    public async Task<ServiceResult> CancelAsync(int bookingId, string userId, CancellationToken ct = default)
    {
        var booking = await bookings.GetForUserAsync(bookingId, userId, ct);
        if (booking is null) return ServiceResult.Fail("Booking not found.");

        var reason = BookingRules.WhyCannotCancel(booking, DateTime.UtcNow);
        if (reason is not null) return ServiceResult.Fail(reason);

        booking.Status = BookingStatus.Cancelled;
        booking.CancelledAtUtc = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("User {UserId} cancelled booking {Reference}", userId, booking.Reference);
        return ServiceResult.Ok();
    }

    /// <summary>"SKB-" + 6 random characters, retried until unused (the unique index is the final guarantee).</summary>
    private async Task<string> NewReferenceAsync(CancellationToken ct)
    {
        while (true)
        {
            var code = new string(Enumerable.Range(0, 6)
                .Select(_ => ReferenceAlphabet[RandomNumberGenerator.GetInt32(ReferenceAlphabet.Length)]).ToArray());
            var reference = $"SKB-{code}";
            if (!await bookings.ReferenceExistsAsync(reference, ct)) return reference;
        }
    }
}
