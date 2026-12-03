using Zrnko.Contracts;
using Zrnko.Notifications.Worker.Features.Emails;

namespace Zrnko.Notifications.Tests;

public sealed class EmailTemplatesTests
{
    [Fact]
    public void Order_confirmation_greets_customer_and_lists_items()
    {
        var email = EmailTemplates.OrderConfirmation(TestEvents.Order());

        Assert.Equal("jana.novakova@example.com", email.Recipient);
        Assert.Equal("Potvrdenie objednávky ZR-2026-000007", email.Subject);
        Assert.Contains("Dobrý deň, Jana", email.Body, StringComparison.Ordinal);
        Assert.Contains("2× Earl Grey s bergamotom", email.Body, StringComparison.Ordinal);
    }

    [Fact]
    public void Invoice_email_links_to_pdf()
    {
        var email = EmailTemplates.InvoiceReady(TestEvents.Invoice());

        Assert.Equal("Faktúra FA-2026-00007", email.Subject);
        Assert.Contains("https://zrnko.example/api/invoices/1/pdf", email.Body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("jana.novakova@example.com", "j***@example.com")]
    [InlineData("x@zrnko.sk", "x***@zrnko.sk")]
    [InlineData("invalid", "***")]
    public void Masks_email_in_logs(string email, string expected) =>
        Assert.Equal(expected, EmailMask.Mask(email));
}
