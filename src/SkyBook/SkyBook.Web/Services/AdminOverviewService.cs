using BaggageRecovery.Contracts;
using SkyBook.Web.Models.Entities;
using SkyBook.Web.Models.ViewModels;
using SkyBook.Web.Repositories;

namespace SkyBook.Web.Services;

public class AdminOverviewService(IAdminOverviewRepository repository, IConfiguration configuration) : IAdminOverviewService
{
    /// <summary>Rows per page: 20, or "Admin:PageSize" from configuration (lets the pager be tested with little data).</summary>
    private int PageSize => Math.Clamp(configuration.GetValue("Admin:PageSize", 20), 1, 200);

    /// <summary>Statuses where the passenger has to do something (answer, pay, collect).</summary>
    private static readonly LostReportStatus[] AwaitingPassenger =
        [LostReportStatus.AwaitingVerification, LostReportStatus.AwaitingPayment, LostReportStatus.ReadyForPickup];

    public async Task<AdminBookingsPageViewModel> GetBookingsAsync(AdminBookingFilterViewModel filter, CancellationToken ct = default)
    {
        var page = Math.Max(1, filter.Page);
        var (items, total) = await repository.SearchBookingsAsync(filter.Q, filter.Status, (page - 1) * PageSize, PageSize, ct);
        if (items.Count == 0 && total > 0) // page number past the end (old link, typed URL): show the last page instead
        {
            page = LastPage(total);
            (items, total) = await repository.SearchBookingsAsync(filter.Q, filter.Status, (page - 1) * PageSize, PageSize, ct);
        }
        return new AdminBookingsPageViewModel
        {
            Filter = filter,
            Result = new PagedResult<AdminBookingRowViewModel>
            {
                Page = page,
                PageSize = PageSize,
                TotalCount = total,
                Items = items.Select(b => new AdminBookingRowViewModel
                {
                    Reference = b.Reference,
                    PassengerName = b.User?.FullName ?? "",
                    PassengerEmail = b.User?.Email ?? "",
                    FlightNumber = b.Flight!.FlightNumber,
                    Route = $"{b.Flight.Origin} → {b.Flight.Destination}",
                    DepartureUtc = b.Flight.DepartureUtc,
                    SeatNumber = b.SeatNumber,
                    BagCount = b.Bags.Count,
                    Status = b.Status,
                    BookedAtUtc = b.BookedAtUtc
                }).ToList()
            }
        };
    }

    public async Task<AdminReportsPageViewModel> GetReportsAsync(AdminReportFilterViewModel filter, CancellationToken ct = default)
    {
        var page = Math.Max(1, filter.Page);
        var (items, total) = await repository.SearchReportsAsync(filter.Q, filter.Status, filter.OpenOnly, (page - 1) * PageSize, PageSize, ct);
        if (items.Count == 0 && total > 0)
        {
            page = LastPage(total);
            (items, total) = await repository.SearchReportsAsync(filter.Q, filter.Status, filter.OpenOnly, (page - 1) * PageSize, PageSize, ct);
        }
        var counts = await repository.CountReportsByStatusAsync(ct);

        return new AdminReportsPageViewModel
        {
            Filter = filter,
            OpenCount = counts.Where(c => LostReportRules.IsOpen(c.Key)).Sum(c => c.Value),
            AwaitingPassengerCount = counts.Where(c => AwaitingPassenger.Contains(c.Key)).Sum(c => c.Value),
            ClosedCount = counts.Where(c => !LostReportRules.IsOpen(c.Key)).Sum(c => c.Value),
            Result = new PagedResult<AdminReportRowViewModel>
            {
                Page = page,
                PageSize = PageSize,
                TotalCount = total,
                Items = items.Select(r =>
                {
                    var flight = r.CheckedBag!.Booking!.Flight!;
                    var paid = r.Payments.FirstOrDefault(p => p.Status == PaymentStatus.Succeeded);
                    return new AdminReportRowViewModel
                    {
                        ReportId = r.Id,
                        TagNumber = r.CheckedBag.TagNumber,
                        PassengerName = r.User?.FullName ?? "",
                        PassengerEmail = r.User?.Email ?? "",
                        FlightNumber = flight.FlightNumber,
                        Route = $"{flight.Origin} → {flight.Destination}",
                        Status = r.Status,
                        CreatedAtUtc = r.CreatedAtUtc,
                        UpdatedAtUtc = r.UpdatedAtUtc,
                        PaidAmount = paid?.Amount,
                        PaidCurrency = paid?.Currency
                    };
                }).ToList()
            }
        };
    }

    private int LastPage(int total) => (int)Math.Ceiling(total / (double)PageSize);

    public async Task<AdminReportDetailsViewModel?> GetReportAsync(Guid reportId, CancellationToken ct = default)
    {
        var r = await repository.GetReportAsync(reportId, ct);
        if (r is null) return null;
        var flight = r.CheckedBag!.Booking!.Flight!;

        return new AdminReportDetailsViewModel
        {
            ReportId = r.Id,
            TagNumber = r.CheckedBag.TagNumber,
            PassengerName = r.User?.FullName ?? "",
            PassengerEmail = r.User?.Email ?? "",
            ContactPhone = r.ContactPhone,
            FlightNumber = flight.FlightNumber,
            Route = $"{flight.Origin} → {flight.Destination}",
            FlightDepartureUtc = flight.DepartureUtc,
            BagType = r.BagType,
            Color = r.Color,
            Brand = r.Brand,
            Description = r.Description,
            LastSeenLocation = r.LastSeenLocation,
            Status = r.Status,
            CreatedAtUtc = r.CreatedAtUtc,
            UpdatedAtUtc = r.UpdatedAtUtc,
            DeliveryAddress = r.DeliveryAddress,
            CollectionMethod = r.CollectionMethod,
            ReceiptConfirmedAtUtc = r.ReceiptConfirmedAtUtc,
            DeliveryProblemDescription = r.DeliveryProblemDescription,
            Resolution = r.Resolution,
            ResolutionNote = r.ResolutionNote,
            Verifications = r.Verifications
                .OrderByDescending(v => v.AskedAtUtc).ThenByDescending(v => v.Id)
                .Select(v => new VerificationViewModel
                {
                    VerificationId = v.VerificationId,
                    Question = v.Question,
                    AskedAtUtc = v.AskedAtUtc,
                    Answer = v.Answer,
                    AnsweredAtUtc = v.AnsweredAtUtc
                }).ToList(),
            Payments = r.Payments
                .OrderByDescending(p => p.CreatedAtUtc)
                .Select(p => new AdminPaymentViewModel
                {
                    TransactionId = p.TransactionId,
                    Status = p.Status,
                    Amount = p.Amount,
                    Currency = p.Currency,
                    CardBrand = p.CardBrand,
                    CardLast4 = p.CardLast4,
                    FailureReason = p.FailureReason,
                    CreatedAtUtc = p.CreatedAtUtc,
                    CompletedAtUtc = p.CompletedAtUtc
                }).ToList(),
            Timeline = r.History
                .OrderByDescending(h => h.ChangedAtUtc).ThenByDescending(h => h.Id)
                .Select(h => new ReportTimelineEntryViewModel
                {
                    Status = h.Status,
                    Note = h.Note,
                    ChangedBy = h.ChangedBy,
                    Source = h.Source,
                    Kind = h.Kind,
                    ChangedAtUtc = h.ChangedAtUtc
                }).ToList()
        };
    }
}
