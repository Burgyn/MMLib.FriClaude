using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Zrnko.Contracts;
using Zrnko.Orders.Api;
using Zrnko.Orders.Api.Clients;
using Zrnko.Orders.Api.Data;
using Zrnko.Orders.Api.Features.PlaceOrder;

namespace Zrnko.Orders.Tests;

public sealed class PlaceOrderHandlerTests
{
    private readonly OrdersDbContext _db = new(new DbContextOptionsBuilder<OrdersDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options);

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 3, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeEventPublisher _events = new();

    [Fact]
    public async Task Places_order_with_catalog_prices_and_publishes_event()
    {
        var handler = CreateHandler(new FakeCatalog(TestOrders.Brazil, TestOrders.Grinder), new FakeWarehouse());
        var request = TestOrders.ValidRequest() with { Lines = [new(TestOrders.Brazil.Id, 2), new(TestOrders.Grinder.Id, 1)] };

        var result = await handler.HandleAsync(request, TestContext.Current.CancellationToken);

        var order = Assert.IsType<PlaceOrderResult.Placed>(result).Order;
        Assert.Equal("ZR-2026-000001", order.OrderNumber);
        Assert.Equal("jana.novakova@example.com", order.CustomerEmail);
        Assert.Equal(114.80m, order.Total);
        Assert.Equal(0m, order.Shipping);

        var (topic, published) = Assert.Single(_events.Published);
        var placed = Assert.IsType<OrderPlaced>(published);
        Assert.Equal(Topics.Orders, topic);
        Assert.Equal(order.Id, placed.OrderId);
        Assert.Equal(order.Total, placed.Total);
        Assert.Equal(2, placed.Lines.Count);
        Assert.Equal(1, await _db.Orders.CountAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Placed_order_tags_request_with_pseudonymous_customer()
    {
        var handler = CreateHandler(new FakeCatalog(TestOrders.Brazil), new FakeWarehouse());
        using var activity = new Activity("POST /api/orders").Start();

        await handler.HandleAsync(TestOrders.ValidRequest(), TestContext.Current.CancellationToken);

        Assert.Equal(
            OrdersTelemetry.PseudonymizeCustomer("jana.novakova@example.com"),
            activity.GetTagItem(OrdersTelemetry.CustomerTag));
    }

    [Fact]
    public async Task Rejected_order_does_not_tag_customer()
    {
        var handler = CreateHandler(new FakeCatalog(TestOrders.Brazil), new FakeWarehouse(ReservationOutcome.OutOfStock));
        using var activity = new Activity("POST /api/orders").Start();

        await handler.HandleAsync(TestOrders.ValidRequest(), TestContext.Current.CancellationToken);

        Assert.Null(activity.GetTagItem(OrdersTelemetry.CustomerTag));
    }

    [Fact]
    public async Task Order_with_unavailable_catalog_does_not_tag_customer()
    {
        var handler = CreateHandler(new FakeCatalog { IsDown = true }, new FakeWarehouse());
        using var activity = new Activity("POST /api/orders").Start();

        await handler.HandleAsync(TestOrders.ValidRequest(), TestContext.Current.CancellationToken);

        Assert.Null(activity.GetTagItem(OrdersTelemetry.CustomerTag));
    }

    [Fact]
    public async Task Out_of_stock_order_is_not_saved_nor_published()
    {
        var handler = CreateHandler(new FakeCatalog(TestOrders.Brazil), new FakeWarehouse(ReservationOutcome.OutOfStock));

        var result = await handler.HandleAsync(TestOrders.ValidRequest(), TestContext.Current.CancellationToken);

        Assert.IsType<PlaceOrderResult.OutOfStock>(result);
        Assert.Empty(_events.Published);
        Assert.Equal(0, await _db.Orders.CountAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Unknown_product_is_rejected_before_reservation()
    {
        var warehouse = new FakeWarehouse();
        var handler = CreateHandler(new FakeCatalog(TestOrders.Grinder), warehouse);

        var result = await handler.HandleAsync(TestOrders.ValidRequest(), TestContext.Current.CancellationToken);

        Assert.Contains("lines", Assert.IsType<PlaceOrderResult.Invalid>(result).Errors.Keys);
        Assert.Empty(warehouse.Reservations);
    }

    [Fact]
    public async Task Unavailable_catalog_returns_unavailable()
    {
        var handler = CreateHandler(new FakeCatalog { IsDown = true }, new FakeWarehouse());

        var result = await handler.HandleAsync(TestOrders.ValidRequest(), TestContext.Current.CancellationToken);

        Assert.Equal("catalog", Assert.IsType<PlaceOrderResult.Unavailable>(result).Service);
    }

    private PlaceOrderHandler CreateHandler(ICatalogClient catalog, IWarehouseClient warehouse) =>
        new(_db, catalog, warehouse, new FakeOrderNumbers(), _events, _time, NullLogger<PlaceOrderHandler>.Instance);
}
