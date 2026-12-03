namespace Zrnko.Contracts;

public sealed record OrderPlaced(
    Guid EventId,
    Guid OrderId,
    string OrderNumber,
    string CustomerEmail,
    string CustomerName,
    IReadOnlyList<OrderLine> Lines,
    decimal Total,
    DateTimeOffset PlacedAt) : IIntegrationEvent;

public sealed record OrderLine(Guid ProductId, string Sku, string Name, int Quantity, decimal UnitPrice);
