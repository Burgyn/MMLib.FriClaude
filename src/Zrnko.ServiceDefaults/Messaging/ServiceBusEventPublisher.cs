using System.Collections.Concurrent;
using Azure.Messaging.ServiceBus;
using Zrnko.Contracts;

namespace Zrnko.ServiceDefaults.Messaging;

internal sealed class ServiceBusEventPublisher(ServiceBusClient client) : IEventPublisher, IAsyncDisposable
{
    private readonly ConcurrentDictionary<string, ServiceBusSender> _senders = new();

    public Task PublishAsync<TEvent>(string topic, TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : IIntegrationEvent
    {
        var message = new ServiceBusMessage(EventSerializer.Serialize(@event))
        {
            MessageId = @event.EventId.ToString(),
            Subject = typeof(TEvent).Name,
            ContentType = "application/json",
        };

        var sender = _senders.GetOrAdd(topic, client.CreateSender);
        return sender.SendMessageAsync(message, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var sender in _senders.Values)
        {
            await sender.DisposeAsync();
        }
    }
}
