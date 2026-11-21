using BaggageRecovery.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace BaggageRecovery.Messaging.Handlers;

/// <summary>
/// Maps the AMQP "type" property (e.g. "LostBagReported") to the CLR type and to a delegate that
/// calls the right IMessageHandler. Filled at startup by AddHandler&lt;TMessage, THandler&gt;().
/// </summary>
public sealed class MessageTypeRegistry
{
    public sealed record Registration(Type MessageType, Func<IServiceProvider, IntegrationEvent, CancellationToken, Task> Invoke);

    private readonly Dictionary<string, Registration> _registrations = new(StringComparer.Ordinal);

    public void Register<TMessage>() where TMessage : IntegrationEvent =>
        _registrations[typeof(TMessage).Name] = new Registration(
            typeof(TMessage),
            (sp, message, ct) => sp.GetRequiredService<IMessageHandler<TMessage>>().HandleAsync((TMessage)message, ct));

    public Registration? Find(string? messageType) =>
        messageType is not null && _registrations.TryGetValue(messageType, out var r) ? r : null;

    public IEnumerable<string> KnownTypes => _registrations.Keys;
}
