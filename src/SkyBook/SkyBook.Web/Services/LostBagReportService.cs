using BaggageRecovery.Contracts;
using BaggageRecovery.Contracts.Events.FromBagTrace;
using BaggageRecovery.Contracts.Events.FromSkyBook;
using BaggageRecovery.Messaging;
using Microsoft.EntityFrameworkCore;
using SkyBook.Web.Data;
using SkyBook.Web.Helpers;
using SkyBook.Web.Models.Entities;
using SkyBook.Web.Models.ViewModels;
using SkyBook.Web.Repositories;

namespace SkyBook.Web.Services;

public class LostBagReportService(
    ILostBagReportRepository reports,
    IUnitOfWork unitOfWork,
    IOutbox outbox,
    ILogger<LostBagReportService> logger) : ILostBagReportService
{
    // ------------------------------------------------------------------ SB-11: list + tracking page

    public async Task<List<LostBagReportSummaryViewModel>> GetMyReportsAsync(string userId, CancellationToken ct = default)
    {
        var list = await reports.ListForUserAsync(userId, ct);
        return list.Select(r =>
        {
            var flight = r.CheckedBag!.Booking!.Flight!;
            return new LostBagReportSummaryViewModel
            {
                ReportId = r.Id,
                TagNumber = r.CheckedBag.TagNumber,
                BagType = r.BagType,
                Color = r.Color,
                FlightNumber = flight.FlightNumber,
                Route = $"{flight.Origin} → {flight.Destination}",
                Status = r.Status,
                CreatedAtUtc = r.CreatedAtUtc,
                UpdatedAtUtc = r.UpdatedAtUtc,
                NeedsPassengerAction = LostReportStatusDisplay.NeedsPassengerAction(r.Status, r.CollectionMethod,
                    r.ReceiptConfirmedAtUtc is not null || r.DeliveryProblemReportedAtUtc is not null)
            };
        }).ToList();
    }

    public async Task<LostBagReportDetailsViewModel?> GetMyReportAsync(Guid reportId, string userId, CancellationToken ct = default)
    {
        var r = await reports.GetForUserAsync(reportId, userId, ct);
        if (r is null) return null;

        var flight = r.CheckedBag!.Booking!.Flight!;
        return new LostBagReportDetailsViewModel
        {
            ReportId = r.Id,
            TagNumber = r.CheckedBag.TagNumber,
            BagType = r.BagType,
            Color = r.Color,
            Brand = r.Brand,
            Description = r.Description,
            LastSeenLocation = r.LastSeenLocation,
            ContactPhone = r.ContactPhone,
            ContactEmail = r.User?.Email ?? "",
            FlightNumber = flight.FlightNumber,
            Route = $"{flight.Origin} → {flight.Destination}",
            FlightDepartureUtc = flight.DepartureUtc,
            Status = r.Status,
            CreatedAtUtc = r.CreatedAtUtc,
            UpdatedAtUtc = r.UpdatedAtUtc,
            CancelledAtUtc = r.CancelledAtUtc,
            // Newest first: the latest news is what the passenger looks for (live entries are added at the top too).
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
                }).ToList(),
            CanEdit = LostReportRules.CanEdit(r.Status),
            CanCancel = LostReportRules.CanCancel(r.Status),
            IsFinal = !LostReportRules.IsOpen(r.Status),
            Cancel = new CancelLostBagReportViewModel { ReportId = r.Id },
            Verifications = BuildVerifications(r),
            AnswerForm = new AnswerVerificationViewModel
            {
                ReportId = r.Id,
                VerificationId = LostReportRules.AnswerableQuestion(r.Status, r.Verifications)?.VerificationId ?? Guid.Empty
            },
            DestinationAirport = flight.Destination,
            LatestDelivery = r.DeliveryUpdates
                .OrderByDescending(d => d.OccurredAtUtc).ThenByDescending(d => d.Id)
                .Select(d => new DeliveryUpdateViewModel { Status = d.Status, CourierName = d.CourierName, Note = d.Note, OccurredAtUtc = d.OccurredAtUtc })
                .FirstOrDefault(),
            Resolution = r.Resolution,
            ResolutionNote = r.ResolutionNote,
            ClosedAtUtc = r.ClosedAtUtc,
            IsPaid = IsPaid(r),
            LatestQuote = BuildLatestQuote(r),
            Payment = r.Payments.Where(p => p.Status == PaymentStatus.Succeeded).Select(p => new PaymentSummaryViewModel
            {
                TransactionId = p.TransactionId,
                Amount = p.Amount,
                Currency = p.Currency,
                CardBrand = p.CardBrand,
                CardLast4 = p.CardLast4,
                PaidAtUtc = p.CompletedAtUtc,
                DeliveryAddress = p.DeliveryAddress
            }).FirstOrDefault(),
            DeliveryForm = new DeliveryFormViewModel
            {
                ReportId = r.Id,
                QuoteId = LostReportRules.LatestQuote(r.Quotes)?.QuoteId ?? Guid.Empty
            },
            CollectionMethod = r.CollectionMethod,
            CollectionChosenAtUtc = r.CollectionChosenAtUtc,
            DeliveryAddress = r.DeliveryAddress,
            CanChooseCollection = LostReportRules.CanChooseCollection(r.Status, r.CollectionMethod),
            CollectionForm = new ChooseCollectionViewModel { ReportId = r.Id, ContactPhone = r.ContactPhone },
            ReceiptConfirmedAtUtc = r.ReceiptConfirmedAtUtc,
            DeliveryProblemReportedAtUtc = r.DeliveryProblemReportedAtUtc,
            DeliveryProblemDescription = r.DeliveryProblemDescription,
            CanConfirmReceipt = LostReportRules.CanConfirmReceipt(r.Status, r.ReceiptConfirmedAtUtc),
            CanReportDeliveryProblem = LostReportRules.CanReportDeliveryProblem(r.Status, r.ReceiptConfirmedAtUtc, r.DeliveryProblemReportedAtUtc),
            ProblemForm = new DeliveryProblemViewModel { ReportId = r.Id }
        };
    }

    private static bool IsPaid(LostBagReport r) => r.PaidAtUtc is not null || LostReportRules.PaidStatuses.Contains(r.Status);

    private static QuoteViewModel? BuildLatestQuote(LostBagReport r)
    {
        var q = LostReportRules.LatestQuote(r.Quotes);
        if (q is null) return null;
        return new QuoteViewModel
        {
            QuoteId = q.QuoteId,
            Amount = q.Amount,
            Currency = q.Currency,
            EstimatedDeliveryUtc = q.EstimatedDeliveryUtc,
            ExpiresAtUtc = q.ExpiresAtUtc,
            IssuedAtUtc = q.IssuedAtUtc,
            BlockedReason = LostReportRules.WhyCannotPay(r.Status, IsPaid(r), r.CollectionMethod, q, r.Quotes, DateTime.UtcNow)
        };
    }

    private static List<VerificationViewModel> BuildVerifications(LostBagReport r)
    {
        var answerable = LostReportRules.AnswerableQuestion(r.Status, r.Verifications);
        return r.Verifications
            .OrderByDescending(v => v.AskedAtUtc).ThenByDescending(v => v.Id)
            .Select(v => new VerificationViewModel
            {
                VerificationId = v.VerificationId,
                Question = v.Question,
                AskedAtUtc = v.AskedAtUtc,
                Answer = v.Answer,
                AnsweredAtUtc = v.AnsweredAtUtc,
                IsAnswerable = v == answerable
            }).ToList();
    }

    // ------------------------------------------------------------------ SB-09: report a lost bag

    public async Task<List<ReportableBagViewModel>> GetReportableBagsAsync(string userId, CancellationToken ct = default)
    {
        var bags = await reports.ListBagsForUserAsync(userId, ct);
        var bagReports = await reports.GetReportSummariesForBagsAsync(bags.Select(b => b.Id), ct);
        var now = DateTime.UtcNow;

        return bags.Select(b => new ReportableBagViewModel
        {
            BagId = b.Id,
            TagNumber = b.TagNumber,
            BagType = b.BagType,
            Color = b.Color,
            Description = b.Description,
            FlightNumber = b.Booking!.Flight!.FlightNumber,
            Route = $"{b.Booking.Flight.Origin} → {b.Booking.Flight.Destination}",
            DepartureUtc = b.Booking.Flight.DepartureUtc,
            ReportAction = BuildReportAction(b, bagReports.GetValueOrDefault(b.Id), now)
        }).ToList();
    }

    public async Task<ServiceResult<ReportLostBagViewModel>> GetNewReportFormAsync(Guid bagId, string userId, CancellationToken ct = default)
    {
        var bag = await reports.GetBagForUserAsync(bagId, userId, ct);
        if (bag is null) return ServiceResult<ReportLostBagViewModel>.NotFound();

        var reason = await WhyCannotReportAsync(bag, ct);
        if (reason is not null) return ServiceResult<ReportLostBagViewModel>.Fail(reason);

        var form = new ReportLostBagViewModel
        {
            CheckedBagId = bag.Id,
            BagType = bag.BagType,
            Color = bag.Color,
            Description = bag.Description,
            ContactPhone = bag.Booking!.User?.PhoneNumber
        };
        FillBagInfo(form, bag);
        return ServiceResult<ReportLostBagViewModel>.Ok(form);
    }

    public async Task<ServiceResult> FillBagInfoAsync(LostBagDetailsFormViewModel form, string userId, CancellationToken ct = default)
    {
        var bag = form switch
        {
            ReportLostBagViewModel { CheckedBagId: { } bagId } => await reports.GetBagForUserAsync(bagId, userId, ct),
            EditLostBagReportViewModel edit => (await reports.GetForUserAsync(edit.ReportId, userId, ct))?.CheckedBag,
            _ => null
        };
        if (bag is null) return ServiceResult.NotFound();
        FillBagInfo(form, bag);
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult<Guid>> CreateAsync(ReportLostBagViewModel form, string userId, CancellationToken ct = default)
    {
        // Ownership is part of the query: another passenger's bag id is simply "not found".
        var bag = form.CheckedBagId is { } id ? await reports.GetBagForUserAsync(id, userId, ct) : null;
        if (bag is null) return ServiceResult<Guid>.NotFound();

        var reason = await WhyCannotReportAsync(bag, ct);
        if (reason is not null) return ServiceResult<Guid>.Fail(reason);
        if (!BagCheckInViewModel.Colors.Contains(form.Color)) return ServiceResult<Guid>.Fail("Choose a colour from the list.");

        var now = DateTime.UtcNow;
        var booking = bag.Booking!;
        var flight = booking.Flight!;
        var user = booking.User!;
        var report = new LostBagReport
        {
            Id = Guid.NewGuid(),
            CheckedBagId = bag.Id,
            UserId = userId,
            BagType = form.BagType!.Value,
            Color = form.Color!,
            Brand = Clean(form.Brand),
            Description = form.Description!.Trim(),
            LastSeenLocation = Clean(form.LastSeenLocation),
            ContactPhone = form.ContactPhone!.Trim(),
            Status = LostReportStatus.Submitted,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        reports.Add(report);
        reports.AddHistory(new ReportStatusHistory
        {
            ReportId = report.Id,
            Status = LostReportStatus.Submitted,
            Note = "You reported the bag missing.",
            ChangedBy = user.FullName,
            Source = HistorySource.Passenger,
            ChangedAtUtc = now
        });

        // Transactional outbox: report + history + outbox row are written by ONE SaveChanges below.
        outbox.Add(new LostBagReported
        {
            CorrelationId = report.Id,
            ReportId = report.Id,
            TagNumber = bag.TagNumber,
            PassengerName = user.FullName,
            PassengerEmail = user.Email ?? "",
            PassengerPhone = report.ContactPhone,
            FlightNumber = flight.FlightNumber,
            Origin = flight.Origin,
            Destination = flight.Destination,
            FlightDateUtc = flight.DepartureUtc,
            BagType = report.BagType,
            Color = report.Color,
            Brand = report.Brand,
            Description = report.Description,
            LastSeenLocation = report.LastSeenLocation
        });

        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            // Practically only the filtered unique index: the same bag reported twice at the same moment (double click, two tabs).
            logger.LogWarning(ex, "Lost report for bag {TagNumber} rejected by the database", bag.TagNumber);
            return ServiceResult<Guid>.Fail($"Bag {bag.TagNumber} already has an open report.");
        }

        logger.LogInformation("User {UserId} reported bag {TagNumber} lost (report {ReportId})", userId, bag.TagNumber, report.Id);
        return ServiceResult<Guid>.Ok(report.Id);
    }

    // ------------------------------------------------------------------ SB-09: edit

    public async Task<ServiceResult<EditLostBagReportViewModel>> GetEditFormAsync(Guid reportId, string userId, CancellationToken ct = default)
    {
        var report = await reports.GetForUserAsync(reportId, userId, ct);
        if (report is null) return ServiceResult<EditLostBagReportViewModel>.NotFound();

        var reason = LostReportRules.WhyCannotEdit(report.Status);
        if (reason is not null) return ServiceResult<EditLostBagReportViewModel>.Fail(reason);

        var form = new EditLostBagReportViewModel
        {
            ReportId = report.Id,
            BagType = report.BagType,
            Color = report.Color,
            Brand = report.Brand,
            Description = report.Description,
            LastSeenLocation = report.LastSeenLocation
        };
        FillBagInfo(form, report.CheckedBag!);
        return ServiceResult<EditLostBagReportViewModel>.Ok(form);
    }

    public async Task<ServiceResult> UpdateAsync(EditLostBagReportViewModel form, string userId, CancellationToken ct = default)
    {
        var report = await reports.GetForUserAsync(form.ReportId, userId, ct);
        if (report is null) return ServiceResult.NotFound();

        // Re-checked on POST: the status may have moved on (e.g. to Verified) since the form was opened.
        var reason = LostReportRules.WhyCannotEdit(report.Status);
        if (reason is not null) return ServiceResult.Fail(reason);
        if (!BagCheckInViewModel.Colors.Contains(form.Color)) return ServiceResult.Fail("Choose a colour from the list.");

        var newBrand = Clean(form.Brand);
        var newDescription = form.Description!.Trim();
        var newLastSeen = Clean(form.LastSeenLocation);
        if (report.BagType == form.BagType && report.Color == form.Color && report.Brand == newBrand
            && report.Description == newDescription && report.LastSeenLocation == newLastSeen)
            return ServiceResult.Ok(); // nothing changed: don't bother BagTrace with an empty update

        var now = DateTime.UtcNow;
        report.BagType = form.BagType!.Value;
        report.Color = form.Color!;
        report.Brand = newBrand;
        report.Description = newDescription;
        report.LastSeenLocation = newLastSeen;
        report.UpdatedAtUtc = now;

        reports.AddHistory(new ReportStatusHistory
        {
            ReportId = report.Id,
            Status = report.Status, // an edit doesn't change the status, but it belongs on the timeline
            Kind = HistoryEntryKind.DetailsUpdated,
            Note = "You updated the bag details.",
            ChangedBy = report.User?.FullName,
            Source = HistorySource.Passenger,
            ChangedAtUtc = now
        });

        outbox.Add(new LostBagReportUpdated
        {
            CorrelationId = report.Id,
            ReportId = report.Id,
            BagType = report.BagType,
            Color = report.Color,
            Brand = report.Brand,
            Description = report.Description,
            LastSeenLocation = report.LastSeenLocation
        });

        return await SaveGuardedAsync(report.Id, ct);
    }

    // ------------------------------------------------------------------ SB-10: cancel

    public async Task<ServiceResult> CancelAsync(CancelLostBagReportViewModel form, string userId, CancellationToken ct = default)
    {
        var report = await reports.GetForUserAsync(form.ReportId, userId, ct);
        if (report is null) return ServiceResult.NotFound();

        var reason = LostReportRules.WhyCannotCancel(report.Status);
        if (reason is not null) return ServiceResult.Fail(reason);

        var now = DateTime.UtcNow;
        var cancelReason = Clean(form.Reason);
        report.Status = LostReportStatus.Cancelled;
        report.CancelledAtUtc = now;
        report.UpdatedAtUtc = now;

        reports.AddHistory(new ReportStatusHistory
        {
            ReportId = report.Id,
            Status = LostReportStatus.Cancelled,
            Note = cancelReason is null ? "You cancelled the report." : $"You cancelled the report: {cancelReason}",
            ChangedBy = report.User?.FullName,
            Source = HistorySource.Passenger,
            ChangedAtUtc = now
        });

        outbox.Add(new LostBagReportCancelled
        {
            CorrelationId = report.Id,
            ReportId = report.Id,
            Reason = cancelReason
        });

        var result = await SaveGuardedAsync(report.Id, ct);
        if (result.Succeeded)
            logger.LogInformation("User {UserId} cancelled lost report {ReportId}", userId, report.Id);
        return result;
    }

    // ------------------------------------------------------------------ SB-26: collection choice (D-014)

    public async Task<ServiceResult> ChooseCollectionAsync(ChooseCollectionViewModel form, string userId, CancellationToken ct = default)
    {
        var report = await reports.GetForUserAsync(form.ReportId, userId, ct);
        if (report is null) return ServiceResult.NotFound();

        var reason = LostReportRules.WhyCannotChooseCollection(report.Status, report.CollectionMethod);
        if (reason is not null) return ServiceResult.Fail(reason);

        var method = form.Method!.Value;
        string? address = null, phone = null;
        if (method == CollectionMethod.HomeDelivery)
        {
            // The view model validated these already; checked again because the rule matters for BagTrace's quote.
            address = Clean(form.DeliveryAddress);
            phone = Clean(form.ContactPhone);
            if (address is null || address.Length < 10) return ServiceResult.Fail("Enter the full delivery address.");
            if (phone is null) return ServiceResult.Fail("Enter a phone number the courier can call.");
        }

        var now = DateTime.UtcNow;
        report.CollectionMethod = method;
        report.CollectionChosenAtUtc = now;
        if (method == CollectionMethod.HomeDelivery)
        {
            report.DeliveryAddress = address;
            report.ContactPhone = phone!; // the courier's number is the passenger's latest contact number
        }
        report.UpdatedAtUtc = now;

        reports.AddHistory(new ReportStatusHistory
        {
            ReportId = report.Id,
            Status = report.Status,
            Kind = HistoryEntryKind.CollectionChosen,
            Note = method == CollectionMethod.AirportPickup
                ? "You chose to collect your bag at the airport baggage desk (free)."
                : $"You chose home delivery to: {address} (phone {phone}). The baggage team will send a quote.",
            ChangedBy = report.User?.FullName,
            Source = HistorySource.Passenger,
            ChangedAtUtc = now
        });

        // Same SaveChanges as the choice: BagTrace hears about it exactly when it is stored.
        outbox.Add(new CollectionMethodChosen
        {
            CorrelationId = report.Id,
            ReportId = report.Id,
            Method = method,
            DeliveryAddress = address,
            ContactPhone = phone
        });

        var result = await SaveGuardedAsync(report.Id, ct);
        if (result.Succeeded)
            logger.LogInformation("User {UserId} chose {Method} for lost report {ReportId}", userId, method, report.Id);
        return result;
    }

    // ------------------------------------------------------------------ SB-27: receipt confirmation (D-015)

    public async Task<ServiceResult> ConfirmReceiptAsync(ConfirmReceiptViewModel form, string userId, CancellationToken ct = default)
    {
        var report = await reports.GetForUserAsync(form.ReportId, userId, ct);
        if (report is null) return ServiceResult.NotFound();

        var reason = LostReportRules.WhyCannotConfirmReceipt(report.Status, report.ReceiptConfirmedAtUtc);
        if (reason is not null) return ServiceResult.Fail(reason);

        var now = DateTime.UtcNow;
        report.ReceiptConfirmedAtUtc = now;
        report.UpdatedAtUtc = now;
        reports.AddHistory(new ReportStatusHistory
        {
            ReportId = report.Id,
            Status = report.Status,
            Kind = HistoryEntryKind.ReceiptConfirmed,
            Note = "You confirmed that your bag was delivered.",
            ChangedBy = report.User?.FullName,
            Source = HistorySource.Passenger,
            ChangedAtUtc = now
        });
        // The passenger only REQUESTS closure: BagTrace owns closing a case and answers with LostReportClosed.
        outbox.Add(new DeliveryReceiptConfirmed { CorrelationId = report.Id, ReportId = report.Id });

        var result = await SaveGuardedAsync(report.Id, ct);
        if (result.Succeeded)
            logger.LogInformation("User {UserId} confirmed receipt for lost report {ReportId}", userId, report.Id);
        return result;
    }

    public async Task<ServiceResult> ReportDeliveryProblemAsync(DeliveryProblemViewModel form, string userId, CancellationToken ct = default)
    {
        var report = await reports.GetForUserAsync(form.ReportId, userId, ct);
        if (report is null) return ServiceResult.NotFound();

        var reason = LostReportRules.WhyCannotReportDeliveryProblem(report.Status, report.ReceiptConfirmedAtUtc,
            report.DeliveryProblemReportedAtUtc);
        if (reason is not null) return ServiceResult.Fail(reason);

        var description = Clean(form.Description);
        if (description is null || description.Length < 10) return ServiceResult.Fail("Describe what went wrong.");

        var now = DateTime.UtcNow;
        report.DeliveryProblemReportedAtUtc = now;
        report.DeliveryProblemDescription = Truncate(description, 500);
        report.UpdatedAtUtc = now;
        reports.AddHistory(new ReportStatusHistory
        {
            ReportId = report.Id,
            Status = report.Status,
            Kind = HistoryEntryKind.DeliveryProblemReported,
            Note = Truncate(description, 1000),
            ChangedBy = report.User?.FullName,
            Source = HistorySource.Passenger,
            ChangedAtUtc = now
        });
        outbox.Add(new DeliveryProblemReported
        {
            CorrelationId = report.Id,
            ReportId = report.Id,
            Description = report.DeliveryProblemDescription!
        });

        var result = await SaveGuardedAsync(report.Id, ct);
        if (result.Succeeded)
            logger.LogInformation("User {UserId} reported a delivery problem for lost report {ReportId}", userId, report.Id);
        return result;
    }

    // ------------------------------------------------------------------ SB-12: status change from BagTrace

    public async Task<ReportMessageResult> ApplyStatusChangeAsync(LostReportStatusChanged message, CancellationToken ct = default)
    {
        // 1. Unknown id: nothing to update. Throwing would retry 3x and dead-letter a message that can never succeed.
        var report = await reports.GetByIdAsync(message.ReportId, ct);
        if (report is null) return ReportMessageResult.Unknown();

        // 2. Submitted is SkyBook's own initial state; BagTrace can't move a report back to it.
        if (message.NewStatus == LostReportStatus.Submitted)
            return new ReportMessageResult(ReportMessageOutcome.NotAllowed, report.UserId, report.Status,
                Detail: "Submitted is SkyBook's own initial status");

        // 3. Final states are final (e.g. the passenger cancelled while this message was in flight).
        if (LostReportRules.FinalStatuses.Contains(report.Status))
            return new ReportMessageResult(ReportMessageOutcome.ReportIsFinal, report.UserId, report.Status);

        // 4. Paid stays paid: the payment is SkyBook's own fact. A delayed BagTrace message (e.g. AwaitingPayment coming
        //    back from the retry queue after the passenger paid) must not reopen "pay" or "edit".
        if (report.PaidAtUtc is not null && LostReportRules.IsBeforePayment(message.NewStatus))
            return new ReportMessageResult(ReportMessageOutcome.NotAllowed, report.UserId, report.Status,
                Detail: $"the passenger already paid for delivery, {message.NewStatus} would go back before Paid");

        // 5. Out of order: RabbitMQ only orders messages within one queue, and a retried message comes back ~10 s later,
        //    so an older change can arrive after a newer one. We compare BagTrace's OccurredAtUtc with the last one we
        //    applied (both stamped by BagTrace's clock) and drop older ones. Equal timestamps are accepted.
        if (report.LastBagTraceStatusAtUtc is { } last && message.OccurredAtUtc < last)
            return new ReportMessageResult(ReportMessageOutcome.Stale, report.UserId, report.Status);

        var now = DateTime.UtcNow;
        // A timestamp from the future (bad clock / hand-typed test) would make every later message look stale; cap it.
        var occurredAt = message.OccurredAtUtc > now ? now : message.OccurredAtUtc;
        var previous = report.Status;

        report.Status = message.NewStatus;
        report.LastBagTraceStatusAtUtc = occurredAt;
        report.UpdatedAtUtc = now;
        // SB-27: a reported delivery problem is open until the baggage team acts on it (a new status, e.g. re-dispatch).
        if (message.NewStatus != previous)
        {
            report.DeliveryProblemReportedAtUtc = null;
            report.DeliveryProblemDescription = null;
        }
        reports.AddHistory(new ReportStatusHistory
        {
            ReportId = report.Id,
            Status = message.NewStatus,
            Note = Truncate(Clean(message.Note), 1000),
            ChangedBy = Truncate(Clean(message.ChangedBy), 100),
            Source = HistorySource.BagTrace,
            ChangedAtUtc = occurredAt,
            MessageId = message.MessageId
        });

        return new ReportMessageResult(ReportMessageOutcome.Applied, report.UserId, previous, report.CheckedBag?.TagNumber, occurredAt,
            report.Status);
    }

    // ------------------------------------------------------------------ SB-17: case closed by BagTrace

    public async Task<ReportMessageResult> ApplyClosedAsync(LostReportClosed message, CancellationToken ct = default)
    {
        var report = await reports.GetByIdAsync(message.ReportId, ct);
        if (report is null) return ReportMessageResult.Unknown();

        // Cancelled/Rejected stay as they are (the passenger withdrew it, or staff rejected it: that IS the ending).
        if (report.Status is LostReportStatus.Cancelled or LostReportStatus.Rejected)
            return new ReportMessageResult(ReportMessageOutcome.ReportIsFinal, report.UserId, report.Status);
        if (report.Status == LostReportStatus.Closed && report.Resolution is not null)
            return new ReportMessageResult(ReportMessageOutcome.AlreadyRecorded, report.UserId, report.Status);

        // No stale check here on purpose: closing is the last word on a case, whatever order the messages arrive in.
        // We still move LastBagTraceStatusAtUtc forward, so a late status change is also dropped as stale (and Closed is final anyway).
        var now = DateTime.UtcNow;
        var closedAt = TextClean.CapToNow(message.OccurredAtUtc, now);
        var note = TextClean.CleanTo(message.Note, 1000);
        var previous = report.Status;

        report.Status = LostReportStatus.Closed;
        report.Resolution = message.Resolution;
        report.ResolutionNote = note;
        report.ClosedAtUtc = closedAt;
        report.UpdatedAtUtc = now;
        if (report.LastBagTraceStatusAtUtc is null || closedAt > report.LastBagTraceStatusAtUtc)
            report.LastBagTraceStatusAtUtc = closedAt;

        var summary = DeliveryDisplay.Resolution(message.Resolution) + "." + (note is null ? "" : $" {note}");
        reports.AddHistory(new ReportStatusHistory
        {
            ReportId = report.Id,
            Status = LostReportStatus.Closed,
            Note = TextClean.Truncate(summary, 1000),
            Source = HistorySource.BagTrace,
            ChangedAtUtc = closedAt,
            MessageId = message.MessageId
        });

        return new ReportMessageResult(ReportMessageOutcome.Applied, report.UserId, previous, report.CheckedBag?.TagNumber,
            closedAt, LostReportStatus.Closed, summary);
    }

    // ------------------------------------------------------------------ helpers

    private async Task<string?> WhyCannotReportAsync(CheckedBag bag, CancellationToken ct)
    {
        var bagReports = await reports.GetReportSummariesForBagsAsync([bag.Id], ct);
        return LostReportRules.WhyCannotReport(bag, bagReports.GetValueOrDefault(bag.Id), DateTime.UtcNow);
    }

    /// <summary>SB-25: one place that turns a bag + its most relevant report into the action shown for it (also used by trips).</summary>
    public static BagReportActionViewModel BuildReportAction(CheckedBag bag, BagReportSummary? report, DateTime nowUtc) => new()
    {
        BagId = bag.Id,
        State = LostReportRules.ReportStateOf(report),
        ReportId = report?.ReportId,
        BlockedReason = LostReportRules.WhyCannotReport(bag, report, nowUtc)
    };

    /// <summary>
    /// SaveChanges with the RowVersion check: if a BagTrace status message changed the report between our read and our
    /// write, EF throws instead of silently overwriting the newer status. The passenger is asked to look again.
    /// </summary>
    private async Task<ServiceResult> SaveGuardedAsync(Guid reportId, CancellationToken ct)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
            return ServiceResult.Ok();
        }
        catch (DbUpdateConcurrencyException ex)
        {
            logger.LogWarning(ex, "Report {ReportId} changed while the passenger was saving", reportId);
            return ServiceResult.Fail("Your report was just updated by the baggage team. Please check its status and try again.");
        }
    }

    private static void FillBagInfo(LostBagDetailsFormViewModel form, CheckedBag bag)
    {
        var flight = bag.Booking!.Flight!;
        form.TagNumber = bag.TagNumber;
        form.FlightLabel = $"{flight.FlightNumber} · {flight.Origin} → {flight.Destination} · {flight.DepartureUtc:dd MMM yyyy}";
    }

    private static string? Truncate(string? value, int max) => value is null || value.Length <= max ? value : value[..max];

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
