using System.Globalization;
using Zrnko.Contracts;

namespace Zrnko.Notifications.Worker.Features.Emails;

public static class EmailTemplates
{
    private static readonly CultureInfo Slovak = CultureInfo.GetCultureInfo("sk-SK");

    public static EmailMessage OrderConfirmation(OrderPlaced order)
    {
        var lines = string.Join(Environment.NewLine, order.Lines.Select(line =>
            $"  • {line.Quantity}× {line.Name} – {Money(line.Quantity * line.UnitPrice)}"));

        var body = $"""
            Dobrý deň, {FirstName(order.CustomerName)},

            ďakujeme za objednávku {order.OrderNumber}. Kávu pražíme do 48 hodín a hneď ju posielame.

            {lines}

            Spolu: {Money(order.Total)}

            Faktúru vám pošleme v samostatnom e-maile.

            Tím Zrnko
            """;

        return new EmailMessage(order.CustomerEmail, $"Potvrdenie objednávky {order.OrderNumber}", body);
    }

    public static EmailMessage InvoiceReady(InvoiceIssued invoice)
    {
        var body = $"""
            Dobrý deň,

            k objednávke {invoice.OrderNumber} sme vystavili faktúru {invoice.InvoiceNumber} na sumu {Money(invoice.Total)}.
            Stiahnuť si ju môžete tu: {invoice.PdfUrl}

            Faktúra je už uhradená, nič ďalšie neplaťte.

            Tím Zrnko
            """;

        return new EmailMessage(invoice.CustomerEmail, $"Faktúra {invoice.InvoiceNumber}", body);
    }

    private static string FirstName(string fullName) =>
        fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault() ?? fullName;

    private static string Money(decimal amount) => amount.ToString("0.00 €", Slovak);
}
