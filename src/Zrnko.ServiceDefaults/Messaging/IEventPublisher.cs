using Zrnko.Contracts;

namespace Zrnko.ServiceDefaults.Messaging;

public interface IEventPublisher
{
    Task PublishAsync<TEvent>(string topic, TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : IIntegrationEvent;
}
