using BaggageRecovery.Contracts.Events.FromSkyBook;

namespace BagTrace.Web.Services;

public interface ICaseIntake
{
    Task ReceiveAsync(LostBagReported message, CancellationToken cancellationToken);
    Task EditAsync(LostBagReportUpdated message, CancellationToken cancellationToken);
    Task CancelAsync(LostBagReportCancelled message, CancellationToken cancellationToken);
}
