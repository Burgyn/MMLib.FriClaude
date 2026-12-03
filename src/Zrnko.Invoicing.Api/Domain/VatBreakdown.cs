namespace Zrnko.Invoicing.Api.Domain;

public sealed record VatBreakdown(decimal Rate, decimal TaxBase, decimal Vat, decimal Total)
{
    public const decimal StandardRate = 0.23m;

    public static VatBreakdown FromGross(decimal total, decimal rate = StandardRate)
    {
        var taxBase = decimal.Round(total / (1 + rate), 2, MidpointRounding.AwayFromZero);
        return new VatBreakdown(rate, taxBase, total - taxBase, total);
    }
}
