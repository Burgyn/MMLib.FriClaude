using Zrnko.Contracts;
using Zrnko.ServiceDefaults.Messaging;

namespace Zrnko.Notifications.Worker.Features.Emails;

public sealed class OnOrderPlaced(EmailOutbox outbox) : IEventHandler<OrderPlaced>
{
    public Task HandleAsync(OrderPlaced @event, CancellationToken cancellationToken) =>
        outbox.SendAsync(@event.EventId, EmailTemplates.OrderConfirmation(@event), cancellationToken);
}
