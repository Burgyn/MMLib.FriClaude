using System.Globalization;
using System.Text;
using Zrnko.Jobs.Api;

namespace Zrnko.Jobs.Reports;

public static class SalesCsv
{
    private const char Separator = ';';
    private static readonly CultureInfo Slovak = CultureInfo.GetCultureInfo("sk-SK");

    public static string Build(DateOnly date, IReadOnlyList<Sale> sales)
    {
        var csv = new StringBuilder();
        csv.AppendLine(string.Join(Separator, "Objednávka", "Čas", "Zákazník", "Počet kusov", "Medzisúčet", "Doprava", "Spolu"));

        foreach (var sale in sales)
        {
            csv.AppendLine(string.Join(Separator,
                sale.OrderNumber,
                sale.PlacedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                sale.CustomerEmail,
                sale.ItemCount.ToString(CultureInfo.InvariantCulture),
                Money(sale.Subtotal),
                Money(sale.Shipping),
                Money(sale.Total)));
        }

        csv.AppendLine(string.Join(Separator,
            $"Spolu za {date:yyyy-MM-dd}",
            string.Empty,
            $"{sales.Count} objednávok",
            sales.Sum(s => s.ItemCount).ToString(CultureInfo.InvariantCulture),
            Money(sales.Sum(s => s.Subtotal)),
            Money(sales.Sum(s => s.Shipping)),
            Money(sales.Sum(s => s.Total))));

        return csv.ToString();
    }

    private static string Money(decimal amount) => amount.ToString("0.00", Slovak);
}
