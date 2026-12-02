using BaggageRecovery.Contracts.Events.FromBagTrace;
using SkyBook.Web.Models.ViewModels;

namespace SkyBook.Web.Services;

/// <summary>
/// Business rules for lost-bag reports. Every passenger-facing method takes the current user's id and only ever
/// touches that user's reports and bags: another user's id gives <see cref="ServiceResult.IsNotFound"/> (→ 404).
/// Each change publishes its message through the outbox in the SAME SaveChanges as the change itself.
/// </summary>
public interface ILostBagReportService
{
    /// <summary>"Lost Bags": the passenger's reports, newest first.</summary>
    Task<List<LostBagReportSummaryViewModel>> GetMyReportsAsync(string userId, CancellationToken ct = default);

    /// <summary>The tracking page of one of the passenger's reports, or null (not found / not theirs).</summary>
    Task<LostBagReportDetailsViewModel?> GetMyReportAsync(Guid reportId, string userId, CancellationToken ct = default);

    /// <summary>The passenger's checked bags, each with whether it can be reported lost right now.</summary>
    Task<List<ReportableBagViewModel>> GetReportableBagsAsync(string userId, CancellationToken ct = default);

    /// <summary>A new report form for one bag, pre-filled from check-in data and the profile phone.</summary>
    Task<ServiceResult<ReportLostBagViewModel>> GetNewReportFormAsync(Guid bagId, string userId, CancellationToken ct = default);

    /// <summary>Re-fills the read-only info (tag, flight) of a posted form that must be shown again.</summary>
    Task<ServiceResult> FillBagInfoAsync(LostBagDetailsFormViewModel form, string userId, CancellationToken ct = default);

    /// <summary>Files the report (status Submitted + first history row) and publishes LostBagReported. Returns the report id.</summary>
    Task<ServiceResult<Guid>> CreateAsync(ReportLostBagViewModel form, string userId, CancellationToken ct = default);

    Task<ServiceResult<EditLostBagReportViewModel>> GetEditFormAsync(Guid reportId, string userId, CancellationToken ct = default);

    /// <summary>Saves the edited details (only before Verified) and publishes LostBagReportUpdated.</summary>
    Task<ServiceResult> UpdateAsync(EditLostBagReportViewModel form, string userId, CancellationToken ct = default);

    /// <summary>Cancels the report (only before Paid): status Cancelled + history, publishes LostBagReportCancelled.</summary>
    Task<ServiceResult> CancelAsync(CancelLostBagReportViewModel form, string userId, CancellationToken ct = default);

    /// <summary>
    /// SB-26: the passenger chooses airport pickup or home delivery (once, after verification). Stores the choice (and the
    /// delivery address) + history, publishes CollectionMethodChosen.
    /// </summary>
    Task<ServiceResult> ChooseCollectionAsync(ChooseCollectionViewModel form, string userId, CancellationToken ct = default);

    /// <summary>SB-27: "I received my bag" at Delivered (once) + history, publishes DeliveryReceiptConfirmed.</summary>
    Task<ServiceResult> ConfirmReceiptAsync(ConfirmReceiptViewModel form, string userId, CancellationToken ct = default);

    /// <summary>SB-27: "Report a problem" at Delivered (one open problem at a time) + history, publishes DeliveryProblemReported.</summary>
    Task<ServiceResult> ReportDeliveryProblemAsync(DeliveryProblemViewModel form, string userId, CancellationToken ct = default);

    /// <summary>
    /// SB-12, called by the message handler: applies a status change sent by BagTrace (status + history row).
    /// Does NOT call SaveChanges: the inbox consumer commits it together with the inbox record.
    /// </summary>
    Task<ReportMessageResult> ApplyStatusChangeAsync(LostReportStatusChanged message, CancellationToken ct = default);

    /// <summary>
    /// SB-17, called by the message handler: the case is finished. Status Closed + resolution + history; from then on the
    /// report is read-only. Does NOT call SaveChanges.
    /// </summary>
    Task<ReportMessageResult> ApplyClosedAsync(LostReportClosed message, CancellationToken ct = default);
}
