using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Zrnko.Invoicing.Api.Domain;

namespace Zrnko.Invoicing.Api.Documents;

public sealed class InvoiceDocument(Invoice invoice, Supplier supplier) : IDocument
{
    private static readonly CultureInfo Slovak = CultureInfo.GetCultureInfo("sk-SK");
    private static readonly NumberFormatInfo MoneyFormat = new()
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = "\u00A0",
    };
    private static readonly TimeZoneInfo Bratislava = TimeZoneInfo.FindSystemTimeZoneById("Europe/Bratislava");

    private static readonly Color Espresso = Color.FromHex("#3B2A20");
    private static readonly Color Crema = Color.FromHex("#C8925B");
    private static readonly Color Foam = Color.FromHex("#F6EFE6");
    private static readonly Color Muted = Color.FromHex("#7A6A5E");
    private static readonly Color Line = Color.FromHex("#E4D8CB");

    static InvoiceDocument() => QuestPDF.Settings.License = LicenseType.Community;

    public DocumentMetadata GetMetadata() => new()
    {
        Title = $"Faktúra {invoice.InvoiceNumber}",
        Author = supplier.Name,
        Subject = $"Faktúra k objednávke {invoice.OrderNumber}",
        Language = "sk-SK",
    };

    public void Compose(IDocumentContainer container) =>
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(44);
            page.PageColor(Colors.White);
            page.DefaultTextStyle(style => style.FontFamily("Lato").FontSize(9.5f).FontColor(Espresso));

            page.Header().Element(ComposeHeader);
            page.Content().PaddingVertical(24).Element(ComposeContent);
            page.Footer().Element(ComposeFooter);
        });

    private void ComposeHeader(IContainer container) =>
        container.Row(row =>
        {
            row.RelativeItem().Column(column =>
            {
                column.Item().Text(text =>
                {
                    text.Span("Zrnko").FontSize(26).Bold().FontColor(Espresso);
                    text.Span(".").FontSize(26).Bold().FontColor(Crema);
                });
                column.Item().Text("Výberová káva, čaj a pomôcky").FontSize(9).FontColor(Muted);
            });

            row.RelativeItem().AlignRight().Column(column =>
            {
                column.Item().AlignRight().Text("FAKTÚRA").FontSize(11).SemiBold().LetterSpacing(0.2f).FontColor(Crema);
                column.Item().AlignRight().Text(invoice.InvoiceNumber).FontSize(20).Bold();
            });
        });

    private void ComposeContent(IContainer container) =>
        container.Column(column =>
        {
            column.Spacing(22);
            column.Item().Element(ComposeParties);
            column.Item().Element(ComposeDates);
            column.Item().Element(ComposeLines);
            column.Item().AlignRight().Element(ComposeTotals);
            column.Item().Element(ComposeNote);
        });

    private void ComposeParties(IContainer container) =>
        container.Row(row =>
        {
            row.Spacing(24);

            row.RelativeItem().Element(box => Party(box, "Dodávateľ", column =>
            {
                column.Item().Text(supplier.Name).SemiBold().FontSize(11);
                column.Item().Text(supplier.Street);
                column.Item().Text(supplier.City);
                column.Item().PaddingTop(6).Text($"IČO: {supplier.CompanyId}");
                column.Item().Text($"DIČ: {supplier.TaxId}");
                column.Item().Text($"IČ DPH: {supplier.VatId}");
            }));

            row.RelativeItem().Element(box => Party(box, "Odberateľ", column =>
            {
                column.Item().Text(invoice.CustomerName).SemiBold().FontSize(11);
                column.Item().Text(invoice.CustomerEmail);
                column.Item().PaddingTop(6).Text($"Objednávka: {invoice.OrderNumber}");
            }));
        });

    private static void Party(IContainer container, string title, Action<ColumnDescriptor> content) =>
        container.Background(Foam).Padding(14).Column(column =>
        {
            column.Spacing(2);
            column.Item().PaddingBottom(6).Text(title.ToUpper(Slovak)).FontSize(8).SemiBold().LetterSpacing(0.15f).FontColor(Muted);
            content(column);
        });

    private void ComposeDates(IContainer container)
    {
        var issued = LocalDate(invoice.IssuedAt);

        container.Row(row =>
        {
            DateCell(row, "Dátum vystavenia", issued);
            DateCell(row, "Dátum dodania", issued);
            DateCell(row, "Dátum splatnosti", issued);
            DateCell(row, "Variabilný symbol", InvoiceNumber.VariableSymbol(invoice.InvoiceNumber));
            DateCell(row, "Forma úhrady", "Platobná karta");
        });
    }

    private static void DateCell(RowDescriptor row, string label, string value) =>
        row.RelativeItem().Column(column =>
        {
            column.Item().Text(label).FontSize(8).FontColor(Muted);
            column.Item().Text(value).SemiBold();
        });

    private void ComposeLines(IContainer container) =>
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.ConstantColumn(24);
                columns.RelativeColumn(5);
                columns.RelativeColumn(1.4f);
                columns.RelativeColumn(1.6f);
                columns.RelativeColumn(1.6f);
            });

            table.Header(header =>
            {
                HeaderCell(header.Cell(), "#");
                HeaderCell(header.Cell(), "Položka");
                HeaderCell(header.Cell().AlignRight(), "Množstvo");
                HeaderCell(header.Cell().AlignRight(), "Cena za ks");
                HeaderCell(header.Cell().AlignRight(), "Spolu");
            });

            var index = 1;
            foreach (var line in invoice.Lines)
            {
                BodyCell(table.Cell()).Text($"{index++}.").FontColor(Muted);
                BodyCell(table.Cell()).Column(column =>
                {
                    column.Item().Text(line.Name).SemiBold();
                    column.Item().Text(line.Sku).FontSize(8).FontColor(Muted);
                });
                BodyCell(table.Cell()).AlignRight().Text($"{line.Quantity} ks");
                BodyCell(table.Cell()).AlignRight().Text(Money(line.UnitPrice));
                BodyCell(table.Cell()).AlignRight().Text(Money(line.LineTotal)).SemiBold();
            }

            if (invoice.Shipping > 0)
            {
                BodyCell(table.Cell()).Text($"{index}.").FontColor(Muted);
                BodyCell(table.Cell()).Text("Doprava – kuriér");
                BodyCell(table.Cell()).AlignRight().Text("1 ks");
                BodyCell(table.Cell()).AlignRight().Text(Money(invoice.Shipping));
                BodyCell(table.Cell()).AlignRight().Text(Money(invoice.Shipping)).SemiBold();
            }
        });

    private static void HeaderCell(IContainer container, string text) =>
        container.BorderBottom(1.2f).BorderColor(Espresso).PaddingBottom(6)
            .Text(text).FontSize(8).SemiBold().LetterSpacing(0.1f).FontColor(Muted);

    private static IContainer BodyCell(IContainer container) =>
        container.BorderBottom(0.6f).BorderColor(Line).PaddingVertical(8);

    private void ComposeTotals(IContainer container)
    {
        var vat = VatBreakdown.FromGross(invoice.Total);
        var rate = $"{vat.Rate * 100:0} %";

        container.Width(240).Column(column =>
        {
            column.Spacing(4);
            TotalRow(column, $"Základ dane {rate}", Money(vat.TaxBase));
            TotalRow(column, $"DPH {rate}", Money(vat.Vat));

            column.Item().PaddingTop(6).Background(Espresso).Padding(12).Row(row =>
            {
                row.RelativeItem().Text("Celkom uhradené").FontColor(Foam).SemiBold();
                row.AutoItem().Text(Money(vat.Total)).FontColor(Colors.White).FontSize(14).Bold();
            });
        });
    }

    private static void TotalRow(ColumnDescriptor column, string label, string value) =>
        column.Item().Row(row =>
        {
            row.RelativeItem().Text(label).FontColor(Muted);
            row.AutoItem().Text(value);
        });

    private static void ComposeNote(IContainer container) =>
        container.BorderLeft(2).BorderColor(Crema).PaddingLeft(10).Column(column =>
        {
            column.Item().Text("Ďakujeme, že pijete výberovú kávu.").SemiBold();
            column.Item().Text("Faktúra bola uhradená platobnou kartou pri objednávke. Nič ďalšie neplaťte.").FontColor(Muted);
        });

    private void ComposeFooter(IContainer container) =>
        container.BorderTop(0.6f).BorderColor(Line).PaddingTop(8).Row(row =>
        {
            row.RelativeItem().Column(column =>
            {
                column.Item().Text($"{supplier.Name} · {supplier.Street}, {supplier.City} · IBAN {supplier.Iban}").FontSize(7.5f).FontColor(Muted);
                column.Item().Text(supplier.Registration).FontSize(7.5f).FontColor(Muted);
                column.Item().Text("Demo e-shop pre prednášku na FRI UNIZA. Doklad nemá právnu platnosť.").FontSize(7.5f).FontColor(Crema);
            });

            row.AutoItem().AlignBottom().Text(text =>
            {
                text.DefaultTextStyle(style => style.FontSize(7.5f).FontColor(Muted));
                text.CurrentPageNumber();
                text.Span(" / ");
                text.TotalPages();
            });
        });

    private static string Money(decimal amount) => amount.ToString("#,##0.00\u00A0€", MoneyFormat);

    private static string LocalDate(DateTimeOffset value) =>
        TimeZoneInfo.ConvertTime(value, Bratislava).ToString("d. M. yyyy", Slovak);
}
