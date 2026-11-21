using SkyBook.Web.Services;

namespace SkyBook.Web.Messaging.Handlers;

/// <summary>
/// One warning format for every "message received but not applied" case, so all five BagTrace handlers log the same way
/// (searchable in the log by "Ignored"). The message is still acked: retrying could never make it apply.
/// </summary>
internal static class ReportMessageLog
{
    public static void Ignored(ILogger logger, string messageType, Guid reportId, Guid messageId, ReportMessageResult result, string what)
    {
        var reason = result.Outcome switch
        {
            ReportMessageOutcome.UnknownReport => "unknown report",
            ReportMessageOutcome.ReportIsFinal => $"the report is already {result.PreviousStatus}",
            ReportMessageOutcome.Stale => "stale (older than the last applied change)",
            ReportMessageOutcome.NotAllowed => result.Detail ?? "not allowed",
            ReportMessageOutcome.AlreadyRecorded => "already recorded",
            ReportMessageOutcome.Invalid => $"invalid payload: {result.Detail}",
            _ => result.Outcome.ToString()
        };
        logger.LogWarning("Ignored {MessageType} ({What}) for report {ReportId}: {Reason} (message {MessageId})",
            messageType, what, reportId, reason, messageId);
    }
}
