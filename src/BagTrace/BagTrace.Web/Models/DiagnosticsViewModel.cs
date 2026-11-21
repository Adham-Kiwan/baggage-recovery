using BaggageRecovery.Messaging.Persistence;

namespace BagTrace.Web.Models;

public class DiagnosticsViewModel
{
    public bool RabbitConnected { get; set; }
    public int PendingOutbox { get; set; }
    public List<MessageLog> Logs { get; set; } = [];
}
