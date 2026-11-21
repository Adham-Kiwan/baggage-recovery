namespace SkyBook.Web.Models.Entities;

/// <summary>Lifecycle of a booking. Stored as a string column so the database stays readable.</summary>
public enum BookingStatus
{
    Confirmed,
    Cancelled
}
