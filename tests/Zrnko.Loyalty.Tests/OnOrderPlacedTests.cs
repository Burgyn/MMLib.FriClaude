using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Zrnko.Contracts;
using Zrnko.Loyalty.Api.Data;
using Zrnko.Loyalty.Api.Features.Points;

namespace Zrnko.Loyalty.Tests;

public sealed class OnOrderPlacedTests
{
    private readonly LoyaltyDbContext _db = new(new DbContextOptionsBuilder<LoyaltyDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options);

    [Fact]
    public async Task Creates_account_with_points_for_first_order()
    {
        await Handle(Order("Jana.Novakova@example.com", 54.70m));

        var account = await _db.Accounts.Include(a => a.History).SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal("jana.novakova@example.com", account.Email);
        Assert.Equal(54, account.Points);
        Assert.Single(account.History);
    }

    [Fact]
    public async Task Accumulates_points_across_orders()
    {
        await Handle(Order("peter@example.com", 60m));
        await Handle(Order("peter@example.com", 45.50m));

        var account = await _db.Accounts.SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal(105, account.Points);
    }

    [Fact]
    public async Task Same_event_delivered_twice_awards_points_once()
    {
        var order = Order("eva@example.com", 30m);

        await Handle(order);
        await Handle(order);

        var account = await _db.Accounts.SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal(30, account.Points);
        Assert.Equal(1, await _db.PointsEntries.CountAsync(TestContext.Current.CancellationToken));
    }

    private Task Handle(OrderPlaced order) =>
        new OnOrderPlaced(_db, NullLogger<OnOrderPlaced>.Instance).HandleAsync(order, TestContext.Current.CancellationToken);

    private static OrderPlaced Order(string email, decimal total) =>
        new(Guid.NewGuid(), Guid.NewGuid(), "ZR-2026-000001", email, "Zákazník", [], total, DateTimeOffset.UtcNow);
}
