using System.ComponentModel.DataAnnotations;
using BaggageRecovery.Contracts;

namespace BagTrace.Web.Models.ViewModels;

public sealed class ReportFilter : IValidatableObject
{
    [Display(Name = "From (UTC)")] public DateOnly? From { get; set; }
    [Display(Name = "Through (UTC)")] public DateOnly? Through { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From > Through)
            yield return new ValidationResult("The start date must be on or before the end date.");
    }

    public string Period => $"{(From is { } start ? start.ToString("yyyy-MM-dd") : "Earliest")} through {(Through is { } end ? end.ToString("yyyy-MM-dd") : "latest")} (UTC, inclusive)";
}

public record ReportCase(DateTime Received, LostReportStatus Status, string Flight, string Origin,
    string Destination, bool Matched, bool PickedUp, bool Delivered, DateTime? RecoveryAt);
public record ReportCount(string Label, int Count);
public record ReportRevenue(string Currency, int Payments, decimal Amount);
public record OperationsReport(ReportFilter Filter, DateTime GeneratedUtc, int Cases, int Matched,
    int Pickups, int Deliveries, int TimedRecoveries, double? AverageHours, IReadOnlyList<ReportCount> Daily,
    IReadOnlyList<ReportCount> Statuses, IReadOnlyList<ReportCount> Flights, IReadOnlyList<ReportCount> Routes,
    IReadOnlyList<ReportRevenue> Revenue)
{
    public double? MatchRate => Cases == 0 ? null : 100d * Matched / Cases;
    public int Recoveries => Pickups + Deliveries;
    public const string CaseDefinition = "Cases use BagTrace receipt date. Status is current. Match rate divides cases with a recorded candidate selection by all cases in the date range.";
    public const string RecoveryDefinition = "Recoveries are confirmed pickups and deliveries. Average hours run from receipt to confirmation for recoveries with valid timestamps.";
    public const string RevenueDefinition = "Delivery revenue uses payment date, regardless of case receipt date. Amounts are grouped by currency.";
}
