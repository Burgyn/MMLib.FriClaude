using Zrnko.Contracts;
using Zrnko.ServiceDefaults.Messaging;

namespace Zrnko.Notifications.Worker.Features.Emails;

public sealed class OnInvoiceIssued(EmailOutbox outbox) : IEventHandler<InvoiceIssued>
{
    public Task HandleAsync(InvoiceIssued @event, CancellationToken cancellationToken) =>
        outbox.SendAsync(@event.EventId, EmailTemplates.InvoiceReady(@event), cancellationToken);
}
