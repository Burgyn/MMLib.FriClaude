namespace Zrnko.Contracts;

public sealed record InvoiceIssued(
    Guid EventId,
    Guid InvoiceId,
    string InvoiceNumber,
    Guid OrderId,
    string OrderNumber,
    string CustomerEmail,
    decimal Total,
    string PdfUrl,
    DateTimeOffset IssuedAt) : IIntegrationEvent;
