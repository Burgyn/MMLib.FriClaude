using System.Diagnostics.Metrics;
using System.Security.Cryptography;
using System.Text;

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

    /// <summary>Span attribute with a pseudonymous customer ID, so dashboards can count unique customers.</summary>
    public const string CustomerTag = "zrnko.customer";

    /// <summary>Stable pseudonym of a customer: a truncated SHA-256 of the normalized e-mail, never the e-mail itself.</summary>
    public static string PseudonymizeCustomer(string email) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(email.Trim().ToLowerInvariant())))[..16];
}
