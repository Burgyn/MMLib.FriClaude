using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Zrnko.Contracts;
using Zrnko.Invoicing.Api;
using Zrnko.Invoicing.Api.Data;
using Zrnko.Invoicing.Api.Features.Invoices;

namespace Zrnko.Invoicing.Tests;

public sealed class OnOrderPlacedTests
{
    private readonly InvoicingDbContext _db = new(new DbContextOptionsBuilder<InvoicingDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
        .Options);

    private readonly FakeInvoiceStorage _storage = new();
    private readonly FakeEventPublisher _events = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 3, 10, 0, 0, TimeSpan.Zero));

    [Fact]
    public async Task Issues_invoice_stores_pdf_and_publishes_event()
    {
        var order = TestInvoices.Order();

        await Handle(order);

        var invoice = await _db.Invoices.SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal("FA-2026-00001", invoice.InvoiceNumber);
        Assert.Equal(order.Total, invoice.Total);
        Assert.True(_storage.Files.ContainsKey(invoice.PdfBlobName));

        var (topic, published) = Assert.Single(_events.Published);
        var issued = Assert.IsType<InvoiceIssued>(published);
        Assert.Equal(Topics.Invoices, topic);
        Assert.Equal(order.OrderId, issued.OrderId);
        Assert.Equal($"https://zrnko.example/api/invoices/{invoice.Id}/pdf", issued.PdfUrl);
    }

    [Fact]
    public async Task Same_order_delivered_twice_issues_one_invoice()
    {
        var order = TestInvoices.Order();

        await Handle(order);
        await Handle(order);

        Assert.Equal(1, await _db.Invoices.CountAsync(TestContext.Current.CancellationToken));
        Assert.Single(_events.Published);
    }

    [Fact]
    public async Task Redelivery_publishes_event_that_failed_before()
    {
        var order = TestInvoices.Order();
        _events.Fails = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() => Handle(order));

        _events.Fails = false;
        await Handle(order);

        Assert.Equal(1, await _db.Invoices.CountAsync(TestContext.Current.CancellationToken));
        Assert.Single(_events.Published);
    }

    private Task Handle(OrderPlaced order) =>
        new OnOrderPlaced(
                _db,
                new FakeInvoiceNumbers(),
                _storage,
                _events,
                Options.Create(new InvoicingOptions { PublicBaseUrl = "https://zrnko.example/" }),
                _time,
                NullLogger<OnOrderPlaced>.Instance)
            .HandleAsync(order, TestContext.Current.CancellationToken);
}
