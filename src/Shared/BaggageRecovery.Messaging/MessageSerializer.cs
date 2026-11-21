using System.Text.Json;
using System.Text.Json.Serialization;
using BaggageRecovery.Contracts;

namespace BaggageRecovery.Messaging;

/// <summary>JSON (de)serialization of messages. Enums travel as strings so the payload is readable in the RabbitMQ UI.</summary>
public sealed class MessageSerializer
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public string Serialize(IntegrationEvent message) =>
        JsonSerializer.Serialize(message, message.GetType(), Options);

    public IntegrationEvent? Deserialize(ReadOnlySpan<byte> body, Type messageType) =>
        JsonSerializer.Deserialize(body, messageType, Options) as IntegrationEvent;
}
