namespace Zrnko.Invoicing.Tests;

public sealed class InvoiceTests
{
    [Fact]
    public void Shipping_is_the_difference_between_total_and_lines()
    {
        var invoice = TestInvoices.Invoice();

        Assert.Equal(33.30m, invoice.LinesTotal);
        Assert.Equal(3.90m, invoice.Shipping);
    }

    [Fact]
    public void Pdf_is_stored_per_year() =>
        Assert.Equal("2026/FA-2026-00007.pdf", TestInvoices.Invoice().PdfBlobName);
}
