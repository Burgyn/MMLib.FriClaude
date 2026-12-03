using System.Text;
using Zrnko.Invoicing.Api.Documents;

namespace Zrnko.Invoicing.Tests;

public sealed class InvoicePdfTests
{
    [Fact]
    public void Renders_a_pdf_document()
    {
        var pdf = InvoicePdf.Render(TestInvoices.Invoice());

        Assert.True(pdf.Length > 1_000);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(pdf, 0, 4));
    }
}
