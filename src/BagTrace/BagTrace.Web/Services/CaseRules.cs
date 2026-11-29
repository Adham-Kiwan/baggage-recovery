using BaggageRecovery.Contracts;

namespace BagTrace.Web.Services;

public static class CaseRules
{
    private static readonly LostReportStatus[] ReceivedActions = [LostReportStatus.Searching, LostReportStatus.Rejected];
    private static readonly LostReportStatus[] SearchingActions = [LostReportStatus.PotentialMatch, LostReportStatus.Rejected];

    public static IReadOnlyList<LostReportStatus> StaffTransitions(LostReportStatus current) => current switch
    {
        LostReportStatus.Received or LostReportStatus.PotentialMatch => ReceivedActions,
        LostReportStatus.Searching => SearchingActions,
        _ => []
    };

    public static bool CanEdit(LostReportStatus current) => current is LostReportStatus.Submitted
        or LostReportStatus.Received or LostReportStatus.Searching or LostReportStatus.PotentialMatch
        or LostReportStatus.AwaitingVerification;

    // SkyBook emits cancellation only when its own report can be cancelled. An in-flight
    // rejection can already exist locally while SkyBook has accepted the withdrawal.
    public static bool CanAcceptCancellation(LostReportStatus current) => CanEdit(current)
        || current is LostReportStatus.Verified or LostReportStatus.AwaitingPayment or LostReportStatus.ReadyForPickup or LostReportStatus.Rejected;
}
