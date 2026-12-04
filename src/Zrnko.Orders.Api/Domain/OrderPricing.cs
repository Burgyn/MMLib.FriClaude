namespace Zrnko.Orders.Api.Domain;

public sealed record OrderTotals(decimal Subtotal, decimal Shipping, decimal Total);

public static class OrderPricing
{
    public const decimal FreeShippingThreshold = 40m;
    public const decimal ShippingFee = 3.90m;

    public static OrderTotals Calculate(IEnumerable<OrderItem> items)
    {
        var subtotal = Subtotal(items);
        var shipping = ShippingFor(subtotal);

        return new OrderTotals(subtotal, shipping, subtotal + shipping);
    }

    private static decimal Subtotal(IEnumerable<OrderItem> items) =>
        items.Sum(item => item.UnitPrice);

    private static decimal ShippingFor(decimal subtotal) =>
        subtotal >= FreeShippingThreshold ? 0m : ShippingFee;
}
