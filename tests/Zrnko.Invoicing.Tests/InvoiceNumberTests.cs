using Zrnko.Invoicing.Api.Domain;

namespace Zrnko.Invoicing.Tests;

public sealed class InvoiceNumberTests
{
    [Theory]
    [InlineData(2026, 1, "FA-2026-00001")]
    [InlineData(2026, 42, "FA-2026-00042")]
    [InlineData(2027, 123456, "FA-2027-123456")]
    public void Numbers_restart_each_year_with_padding(int year, int sequence, string expected) =>
        Assert.Equal(expected, InvoiceNumber.Format(year, sequence));

    [Fact]
    public void Rejects_non_positive_sequence() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => InvoiceNumber.Format(2026, 0));

    [Fact]
    public void Variable_symbol_contains_only_digits() =>
        Assert.Equal("202600042", InvoiceNumber.VariableSymbol("FA-2026-00042"));
}
