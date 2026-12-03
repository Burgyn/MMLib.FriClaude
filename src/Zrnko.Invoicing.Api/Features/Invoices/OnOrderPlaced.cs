using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Zrnko.Contracts;
using Zrnko.Invoicing.Api.Data;
using Zrnko.Invoicing.Api.Documents;
using Zrnko.Invoicing.Api.Domain;
using Zrnko.Invoicing.Api.Storage;
using Zrnko.ServiceDefaults.Messaging;

namespace Zrnko.Invoicing.Api.Features.Invoices;

public sealed partial class OnOrderPlaced(
    InvoicingDbContext db,
    IInvoiceNumberGenerator invoiceNumbers,
    IInvoiceStorage storage,
    IEventPublisher events,
    IOptions<InvoicingOptions> options,
    TimeProvider time,
    ILogger<OnOrderPlaced> logger) : IEventHandler<OrderPlaced>
{
    public async Task HandleAsync(OrderPlaced @event, CancellationToken cancellationToken)
    {
        var invoice = await db.Invoices.FirstOrDefaultAsync(i => i.OrderId == @event.OrderId, cancellationToken)
                      ?? await IssueAsync(@event, cancellationToken);

        if (invoice.PublishedAt is null)
        {
            await PublishAsync(invoice, cancellationToken);
        }
    }

    private async Task<Invoice> IssueAsync(OrderPlaced @event, CancellationToken cancellationToken)
    {
        var strategy = db.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            var issuedAt = time.GetUtcNow();
            var invoice = new Invoice
            {
                Id = Guid.CreateVersion7(),
                InvoiceNumber = await invoiceNumbers.NextAsync(issuedAt.Year, cancellationToken),
                OrderId = @event.OrderId,
                OrderNumber = @event.OrderNumber,
                CustomerName = @event.CustomerName,
                CustomerEmail = @event.CustomerEmail,
                Lines = @event.Lines.Select(line => new InvoiceLine(line.Sku, line.Name, line.Quantity, line.UnitPrice)).ToList(),
                Total = @event.Total,
                IssuedAt = issuedAt,
            };

            await storage.SaveAsync(invoice.PdfBlobName, InvoicePdf.Render(invoice), cancellationToken);

            db.Invoices.Add(invoice);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            LogIssued(invoice.InvoiceNumber, invoice.OrderNumber);
            return invoice;
        });
    }

    private async Task PublishAsync(Invoice invoice, CancellationToken cancellationToken)
    {
        var issued = new InvoiceIssued(
            Guid.CreateVersion7(),
            invoice.Id,
            invoice.InvoiceNumber,
            invoice.OrderId,
            invoice.OrderNumber,
            invoice.CustomerEmail,
            invoice.Total,
            options.Value.PdfUrlFor(invoice.Id),
            invoice.IssuedAt);

        await events.PublishAsync(Topics.Invoices, issued, cancellationToken);

        invoice.PublishedAt = time.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Invoice {InvoiceNumber} issued for order {OrderNumber}")]
    private partial void LogIssued(string invoiceNumber, string orderNumber);
}
