namespace BaggageRecovery.Contracts;

/// <summary>Declares the RabbitMQ routing key a message is published with.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RoutingKeyAttribute(string key) : Attribute
{
    public string Key { get; } = key;

    public static string For(Type messageType) =>
        messageType.GetCustomAttributes(typeof(RoutingKeyAttribute), false) is [RoutingKeyAttribute attr, ..]
            ? attr.Key
            : throw new InvalidOperationException($"{messageType.Name} has no [RoutingKey] attribute.");
}
