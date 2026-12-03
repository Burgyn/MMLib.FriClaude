using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Zrnko.Notifications.Worker.Data;
using Zrnko.Notifications.Worker.Features.Emails;

namespace Zrnko.Notifications.Tests;

public sealed class EmailHandlersTests
{
    private readonly NotificationsDbContext _db = new(new DbContextOptionsBuilder<NotificationsDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options);

    private EmailOutbox Outbox => new(_db, new FakeTimeProvider(), NullLogger<EmailOutbox>.Instance);

    [Fact]
    public async Task Order_and_invoice_each_send_one_email()
    {
        await new OnOrderPlaced(Outbox).HandleAsync(TestEvents.Order(), TestContext.Current.CancellationToken);
        await new OnInvoiceIssued(Outbox).HandleAsync(TestEvents.Invoice(), TestContext.Current.CancellationToken);

        var subjects = await _db.SentEmails.Select(e => e.Subject).ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(2, subjects.Count);
        Assert.Contains("Faktúra FA-2026-00007", subjects);
    }

    [Fact]
    public async Task Same_event_delivered_twice_sends_one_email()
    {
        var order = TestEvents.Order();

        await new OnOrderPlaced(Outbox).HandleAsync(order, TestContext.Current.CancellationToken);
        await new OnOrderPlaced(Outbox).HandleAsync(order, TestContext.Current.CancellationToken);

        Assert.Equal(1, await _db.SentEmails.CountAsync(TestContext.Current.CancellationToken));
    }
}
