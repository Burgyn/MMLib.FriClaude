namespace Zrnko.Invoicing.Api;

public sealed class InvoicingOptions
{
    public const string SectionName = "Invoicing";

    public string? PublicBaseUrl { get; set; }

    public string PdfUrlFor(Guid invoiceId) =>
        $"{PublicBaseUrl?.TrimEnd('/')}/api/invoices/{invoiceId}/pdf";
}
