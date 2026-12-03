namespace Zrnko.Invoicing.Api.Domain;

public sealed class Invoice
{
    public Guid Id { get; init; }
    public required string InvoiceNumber { get; init; }
    public Guid OrderId { get; init; }
    public required string OrderNumber { get; init; }
    public required string CustomerName { get; init; }
    public required string CustomerEmail { get; init; }
    public List<InvoiceLine> Lines { get; init; } = [];
    public decimal Total { get; init; }
    public DateTimeOffset IssuedAt { get; init; }
    public DateTimeOffset? PublishedAt { get; set; }

    public decimal LinesTotal => Lines.Sum(line => line.LineTotal);

    public decimal Shipping => Total - LinesTotal;

    public string PdfBlobName => $"{IssuedAt.Year}/{InvoiceNumber}.pdf";
}

public sealed record InvoiceLine(string Sku, string Name, int Quantity, decimal UnitPrice)
{
    public decimal LineTotal => Quantity * UnitPrice;
}
