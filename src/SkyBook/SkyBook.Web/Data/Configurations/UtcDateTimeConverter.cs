using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace SkyBook.Web.Data.Configurations;

/// <summary>
/// SQL Server's datetime2 has no time-zone info, so EF reads values back as DateTimeKind.Unspecified.
/// We only ever store UTC, so this converter marks values as UTC when reading them.
/// That way they serialize with a trailing "Z" in messages (e.g. BagCheckedIn.DepartureUtc).
/// </summary>
public class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    toDb => toDb,
    fromDb => DateTime.SpecifyKind(fromDb, DateTimeKind.Utc));
