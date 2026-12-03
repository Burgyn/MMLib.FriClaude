namespace Zrnko.Orders.Api.Domain;

public sealed class Order
{
    public Guid Id { get; init; }
    public required string OrderNumber { get; init; }
    public required string CustomerEmail { get; init; }
    public required string CustomerName { get; init; }
    public required ShippingAddress Address { get; init; }
    public List<OrderItem> Items { get; init; } = [];
    public decimal Subtotal { get; init; }
    public decimal Shipping { get; init; }
    public decimal Total { get; init; }
    public OrderStatus Status { get; init; } = OrderStatus.Placed;
    public DateTimeOffset PlacedAt { get; init; }
}
