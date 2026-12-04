using Zrnko.Orders.Api;

namespace Zrnko.Orders.Tests;

public sealed class OrdersTelemetryTests
{
    [Fact]
    public void Customer_pseudonym_is_stable_and_ignores_case_and_whitespace()
    {
        var pseudonym = OrdersTelemetry.PseudonymizeCustomer("jana.novakova@example.com");

        Assert.Equal(pseudonym, OrdersTelemetry.PseudonymizeCustomer("  Jana.Novakova@Example.com "));
        Assert.Equal(16, pseudonym.Length);
    }

    [Fact]
    public void Customer_pseudonym_does_not_contain_the_email()
    {
        var pseudonym = OrdersTelemetry.PseudonymizeCustomer("jana.novakova@example.com");

        Assert.DoesNotContain("jana", pseudonym, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("@", pseudonym, StringComparison.Ordinal);
    }

    [Fact]
    public void Different_customers_get_different_pseudonyms()
    {
        Assert.NotEqual(
            OrdersTelemetry.PseudonymizeCustomer("jana.novakova@example.com"),
            OrdersTelemetry.PseudonymizeCustomer("peter.horvath@example.com"));
    }
}
