namespace Zrnko.Orders.Api.Domain;

public sealed record OrderTotals(decimal Subtotal, decimal Shipping, decimal Total);

public static class OrderPricing
{
    public const decimal FreeShippingThreshold = 40m;
    public const decimal ShippingFee = 3.90m;

    public static OrderTotals Calculate(IEnumerable<OrderItem> items)
    {
        var subtotal = items.Sum(item => item.LineTotal);
        var shipping = subtotal >= FreeShippingThreshold ? 0m : ShippingFee;

        return new OrderTotals(subtotal, shipping, subtotal + shipping);
    }
}
