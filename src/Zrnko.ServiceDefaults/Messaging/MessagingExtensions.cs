using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Zrnko.Contracts;

namespace Zrnko.ServiceDefaults.Messaging;

public static class MessagingExtensions
{
    public const string ConnectionName = "messaging";

    public static IHostApplicationBuilder AddEventBus(this IHostApplicationBuilder builder)
    {
        builder.AddAzureServiceBusClient(ConnectionName);
        builder.Services.TryAddSingleton<IEventPublisher, ServiceBusEventPublisher>();

        return builder;
    }

    public static IHostApplicationBuilder AddEventHandler<TEvent, THandler>(
        this IHostApplicationBuilder builder,
        string topic,
        string subscription)
        where TEvent : IIntegrationEvent
        where THandler : class, IEventHandler<TEvent>
    {
        builder.Services.AddScoped<IEventHandler<TEvent>, THandler>();
        builder.Services.AddSingleton<IHostedService>(services =>
            ActivatorUtilities.CreateInstance<EventSubscriber<TEvent>>(services, new EventSubscription(topic, subscription)));

        return builder;
    }
}
