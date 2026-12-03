using Zrnko.Contracts;

namespace Zrnko.ServiceDefaults.Messaging;

public interface IEventHandler<in TEvent> where TEvent : IIntegrationEvent
{
    Task HandleAsync(TEvent @event, CancellationToken cancellationToken);
}
