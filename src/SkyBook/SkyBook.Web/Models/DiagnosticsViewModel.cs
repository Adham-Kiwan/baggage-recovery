using BaggageRecovery.Messaging.Persistence;

namespace SkyBook.Web.Models;

public class DiagnosticsViewModel
{
    public bool RabbitConnected { get; set; }
    public int PendingOutbox { get; set; }
    public List<MessageLog> Logs { get; set; } = [];
}
