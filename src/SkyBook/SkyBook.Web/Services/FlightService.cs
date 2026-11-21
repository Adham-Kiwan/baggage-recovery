using Microsoft.EntityFrameworkCore;
using SkyBook.Web.Data;
using SkyBook.Web.Models.Entities;
using SkyBook.Web.Models.ViewModels;
using SkyBook.Web.Repositories;

namespace SkyBook.Web.Services;

public class FlightService(IFlightRepository flights, IUnitOfWork unitOfWork, ILogger<FlightService> logger) : IFlightService
{
    private const string DuplicateError = "A flight with this number already departs at that time.";

    public async Task<List<FlightListItemViewModel>> ListAsync(CancellationToken ct = default)
    {
        var all = await flights.ListAllAsync(ct);
        var booked = await flights.CountConfirmedBookingsAsync(all.Select(f => f.Id), ct);
        return all.Select(f => FlightListItemViewModel.From(f, booked.GetValueOrDefault(f.Id))).ToList();
    }

    public async Task<List<FlightListItemViewModel>> SearchAsync(FlightSearchViewModel search, CancellationToken ct = default)
    {
        var origin = search.Origin?.Trim().ToUpperInvariant();
        var destination = search.Destination?.Trim().ToUpperInvariant();
        // Only flights that haven't departed yet can be booked, so only those are searchable.
        var found = await flights.SearchAsync(origin, destination, search.Date, DateTime.UtcNow, ct);
        var booked = await flights.CountConfirmedBookingsAsync(found.Select(f => f.Id), ct);
        return found.Select(f => FlightListItemViewModel.From(f, booked.GetValueOrDefault(f.Id))).ToList();
    }

    public Task<Flight?> GetAsync(int id, CancellationToken ct = default) => flights.GetByIdAsync(id, ct);

    public async Task<FlightFormViewModel?> GetFormAsync(int id, CancellationToken ct = default)
    {
        var flight = await flights.GetByIdAsync(id, ct);
        if (flight is null) return null;
        var booked = await flights.CountConfirmedBookingsAsync([id], ct);
        return new FlightFormViewModel
        {
            Id = flight.Id,
            FlightNumber = flight.FlightNumber,
            Origin = flight.Origin,
            Destination = flight.Destination,
            DepartureUtc = flight.DepartureUtc,
            ArrivalUtc = flight.ArrivalUtc,
            Capacity = flight.Capacity,
            BookedSeats = booked.GetValueOrDefault(id)
        };
    }

    public async Task<ServiceResult<int>> CreateAsync(FlightFormViewModel form, CancellationToken ct = default)
    {
        var flight = new Flight();
        Apply(form, flight);

        if (await flights.ExistsAsync(flight.FlightNumber, flight.DepartureUtc, null, ct))
            return ServiceResult<int>.Fail(DuplicateError);

        flights.Add(flight);
        if (!await TrySaveAsync(ct)) return ServiceResult<int>.Fail(DuplicateError);

        logger.LogInformation("Flight {FlightNumber} ({FlightId}) created for {DepartureUtc:u}", flight.FlightNumber, flight.Id, flight.DepartureUtc);
        return ServiceResult<int>.Ok(flight.Id);
    }

    public async Task<ServiceResult> UpdateAsync(int id, FlightFormViewModel form, CancellationToken ct = default)
    {
        var flight = await flights.GetByIdAsync(id, ct);
        if (flight is null) return ServiceResult.Fail("This flight no longer exists.");

        var booked = (await flights.CountConfirmedBookingsAsync([id], ct)).GetValueOrDefault(id);
        if (form.Capacity < booked)
            return ServiceResult.Fail($"Capacity can't be lower than the {booked} seats already booked.");

        Apply(form, flight);
        if (await flights.ExistsAsync(flight.FlightNumber, flight.DepartureUtc, id, ct))
            return ServiceResult.Fail(DuplicateError);

        if (!await TrySaveAsync(ct)) return ServiceResult.Fail(DuplicateError);
        logger.LogInformation("Flight {FlightNumber} ({FlightId}) updated", flight.FlightNumber, flight.Id);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken ct = default)
    {
        var flight = await flights.GetByIdAsync(id, ct);
        if (flight is null) return ServiceResult.Fail("This flight no longer exists.");

        // Business rule: bookings (even cancelled ones) are history we must keep, so the flight stays.
        if (await flights.HasBookingsAsync(id, ct))
            return ServiceResult.Fail($"Flight {flight.FlightNumber} can't be deleted because it has bookings.");

        flights.Remove(flight);
        await unitOfWork.SaveChangesAsync(ct);
        logger.LogInformation("Flight {FlightNumber} ({FlightId}) deleted", flight.FlightNumber, id);
        return ServiceResult.Ok();
    }

    /// <summary>Copies the form onto the entity, normalising codes to upper case and times to UTC.</summary>
    private static void Apply(FlightFormViewModel form, Flight flight)
    {
        flight.FlightNumber = form.FlightNumber.Trim().ToUpperInvariant();
        flight.Origin = form.Origin.Trim().ToUpperInvariant();
        flight.Destination = form.Destination.Trim().ToUpperInvariant();
        // The form's datetime-local value has no time zone; the UI labels it as UTC, so we mark it as UTC.
        flight.DepartureUtc = DateTime.SpecifyKind(form.DepartureUtc!.Value, DateTimeKind.Utc);
        flight.ArrivalUtc = DateTime.SpecifyKind(form.ArrivalUtc!.Value, DateTimeKind.Utc);
        flight.Capacity = form.Capacity!.Value;
    }

    /// <summary>The unique index is the last line of defence if two admins save the same flight at once.</summary>
    private async Task<bool> TrySaveAsync(CancellationToken ct)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex)
        {
            logger.LogWarning(ex, "Flight save rejected by the database (duplicate number + departure?)");
            return false;
        }
    }
}
