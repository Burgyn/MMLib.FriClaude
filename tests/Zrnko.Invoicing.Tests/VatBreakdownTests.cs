using Zrnko.Invoicing.Api.Domain;

namespace Zrnko.Invoicing.Tests;

public sealed class VatBreakdownTests
{
    [Theory]
    [InlineData(123.00, 100.00, 23.00)]
    [InlineData(16.80, 13.66, 3.14)]
    [InlineData(0.01, 0.01, 0.00)]
    public void Splits_gross_total_into_base_and_vat(decimal total, decimal taxBase, decimal vat)
    {
        var breakdown = VatBreakdown.FromGross(total);

        Assert.Equal(taxBase, breakdown.TaxBase);
        Assert.Equal(vat, breakdown.Vat);
        Assert.Equal(total, breakdown.TaxBase + breakdown.Vat);
    }
}
