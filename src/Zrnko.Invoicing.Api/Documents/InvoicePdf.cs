using QuestPDF.Fluent;
using Zrnko.Invoicing.Api.Domain;

namespace Zrnko.Invoicing.Api.Documents;

public static class InvoicePdf
{
    public static byte[] Render(Invoice invoice) => new InvoiceDocument(invoice, Supplier.Zrnko).GeneratePdf();
}
