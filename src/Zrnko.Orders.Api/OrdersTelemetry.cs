using System.Diagnostics.Metrics;

namespace Zrnko.Orders.Api;

public static class OrdersTelemetry
{
    private static readonly Meter Meter = new("Zrnko.Orders");

    public static readonly Counter<long> OrdersPlaced =
        Meter.CreateCounter<long>("zrnko.orders.placed", description: "Number of successfully placed orders");

    public static readonly Counter<long> OrdersRejected =
        Meter.CreateCounter<long>("zrnko.orders.rejected", description: "Number of orders rejected because of stock or availability");

    public static readonly Histogram<double> OrderValue =
        Meter.CreateHistogram<double>("zrnko.orders.value", unit: "EUR", description: "Total value of placed orders");
}
