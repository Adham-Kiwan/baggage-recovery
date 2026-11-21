using BaggageRecovery.Contracts;
using BaggageRecovery.Messaging.Configuration;
using BaggageRecovery.Messaging.Handlers;
using BaggageRecovery.Messaging.Hosting;
using BaggageRecovery.Messaging.Persistence;
using BaggageRecovery.Messaging.Rabbit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BaggageRecovery.Messaging;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers RabbitMQ, the outbox publisher and the inbox consumer for an app.
    /// Usage:
    ///   builder.Services.AddRabbitMqMessaging&lt;ApplicationDbContext&gt;(builder.Configuration)
    ///       .AddHandler&lt;LostBagReported, LostBagReportedHandler&gt;();
    /// </summary>
    public static MessagingBuilder AddRabbitMqMessaging<TDbContext>(this IServiceCollection services, IConfiguration configuration)
        where TDbContext : DbContext, IMessagingDbContext
    {
        services.Configure<RabbitMqOptions>(configuration.GetSection(RabbitMqOptions.SectionName));
        services.Configure<MessagingOptions>(configuration.GetSection(MessagingOptions.SectionName));

        var registry = new MessageTypeRegistry();
        services.AddSingleton(registry);
        services.AddSingleton<MessageSerializer>();
        services.AddSingleton<RabbitMqConnection>();
        services.AddSingleton<RabbitMqPublisher>();
        services.AddScoped<IOutbox, Outbox<TDbContext>>();

        services.AddHostedService<OutboxPublisherService<TDbContext>>();
        services.AddHostedService<InboxConsumerService<TDbContext>>();

        services.AddHealthChecks().AddCheck<RabbitMqHealthCheck>("rabbitmq");

        return new MessagingBuilder(services, registry);
    }
}

public sealed class MessagingBuilder(IServiceCollection services, MessageTypeRegistry registry)
{
    /// <summary>Subscribe this app to a message type with the given handler.</summary>
    public MessagingBuilder AddHandler<TMessage, THandler>()
        where TMessage : IntegrationEvent
        where THandler : class, IMessageHandler<TMessage>
    {
        services.AddScoped<IMessageHandler<TMessage>, THandler>();
        registry.Register<TMessage>();
        return this;
    }
}
