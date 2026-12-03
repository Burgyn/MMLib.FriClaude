using Zrnko.Orders.Api.Domain;

namespace Zrnko.Orders.Api.Features;

public sealed record OrderLineResponse(Guid ProductId, string Sku, string Name, int Quantity, decimal UnitPrice, decimal LineTotal);

public sealed record OrderResponse(
    Guid Id,
    string OrderNumber,
    string Status,
    string CustomerEmail,
    string CustomerName,
    ShippingAddress Address,
    IReadOnlyList<OrderLineResponse> Lines,
    decimal Subtotal,
    decimal Shipping,
    decimal Total,
    DateTimeOffset PlacedAt,
    string? InvoiceNumber = null,
    string? InvoiceUrl = null)
{
    public static OrderResponse From(Order order) =>
        new(order.Id,
            order.OrderNumber,
            order.Status.ToString(),
            order.CustomerEmail,
            order.CustomerName,
            order.Address,
            order.Items.Select(i => new OrderLineResponse(i.ProductId, i.Sku, i.Name, i.Quantity, i.UnitPrice, i.LineTotal)).ToList(),
            order.Subtotal,
            order.Shipping,
            order.Total,
            order.PlacedAt);
}
