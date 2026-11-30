using BaggageRecovery.Contracts.Events.FromSkyBook;
using BaggageRecovery.Messaging.Handlers;
using BagTrace.Web.Services;

namespace BagTrace.Web.Messaging.Handlers;

public sealed class VerificationAnsweredHandler(ICaseRecoveryService recovery) : IMessageHandler<VerificationAnswered>
{
    public Task HandleAsync(VerificationAnswered message, CancellationToken cancellationToken) =>
        recovery.AnswerAsync(message, cancellationToken);
}
