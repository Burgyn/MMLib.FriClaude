using Zrnko.Orders.Api.Domain;

namespace Zrnko.Orders.Tests;

public sealed class OrderPricingTests
{
    [Fact]
    public void Small_order_pays_shipping()
    {
        var totals = OrderPricing.Calculate([Item(quantity: 1, unitPrice: 12.90m)]);

        Assert.Equal(new OrderTotals(12.90m, OrderPricing.ShippingFee, 16.80m), totals);
    }

    [Fact]
    public void Order_at_threshold_ships_for_free()
    {
        var totals = OrderPricing.Calculate([Item(quantity: 2, unitPrice: 20m)]);

        Assert.Equal(new OrderTotals(40m, 0m, 40m), totals);
    }

    [Fact]
    public void Subtotal_sums_all_lines()
    {
        var totals = OrderPricing.Calculate([Item(2, 13.90m), Item(1, 29.90m), Item(3, 6.90m)]);

        Assert.Equal(78.40m, totals.Subtotal);
        Assert.Equal(78.40m, totals.Total);
    }

    private static OrderItem Item(int quantity, decimal unitPrice) =>
        new(Guid.NewGuid(), "ZR-TEST", "Testovacia káva", quantity, unitPrice);
}
