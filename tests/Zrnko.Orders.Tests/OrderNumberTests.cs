using Zrnko.Orders.Api.Domain;

namespace Zrnko.Orders.Tests;

public sealed class OrderNumberTests
{
    [Theory]
    [InlineData(2026, 1, "ZR-2026-000001")]
    [InlineData(2026, 4217, "ZR-2026-004217")]
    [InlineData(2027, 1234567, "ZR-2027-1234567")]
    public void Formats_year_and_padded_sequence(int year, long sequence, string expected) =>
        Assert.Equal(expected, OrderNumber.Format(year, sequence));

    [Fact]
    public void Rejects_non_positive_sequence() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => OrderNumber.Format(2026, 0));
}
