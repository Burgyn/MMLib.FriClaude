using Zrnko.Contracts;
using Zrnko.Orders.Api.Clients;
using Zrnko.Orders.Api.Data;
using Zrnko.ServiceDefaults.Messaging;

namespace Zrnko.Orders.Tests;

internal sealed class FakeCatalog(params CatalogProduct[] products) : ICatalogClient
{
    public bool IsDown { get; init; }

    public Task<IReadOnlyDictionary<Guid, CatalogProduct>> GetProductsAsync(CancellationToken cancellationToken) =>
        IsDown
            ? throw new ServiceUnavailableException("catalog", new HttpRequestException("down"))
            : Task.FromResult<IReadOnlyDictionary<Guid, CatalogProduct>>(products.ToDictionary(p => p.Id));
}

internal sealed class FakeWarehouse(ReservationOutcome outcome = ReservationOutcome.Reserved) : IWarehouseClient
{
    public List<(Guid OrderId, IReadOnlyList<StockRequest> Lines)> Reservations { get; } = [];

    public Task<ReservationOutcome> ReserveAsync(Guid orderId, IReadOnlyList<StockRequest> lines, CancellationToken cancellationToken)
    {
        Reservations.Add((orderId, lines));
        return Task.FromResult(outcome);
    }
}

internal sealed class FakeOrderNumbers : IOrderNumberGenerator
{
    private long _sequence;

    public Task<string> NextAsync(DateTimeOffset placedAt, CancellationToken cancellationToken) =>
        Task.FromResult(Zrnko.Orders.Api.Domain.OrderNumber.Format(placedAt.Year, Interlocked.Increment(ref _sequence)));
}

internal sealed class FakeEventPublisher : IEventPublisher
{
    public List<(string Topic, IIntegrationEvent Event)> Published { get; } = [];

    public Task PublishAsync<TEvent>(string topic, TEvent @event, CancellationToken cancellationToken = default)
        where TEvent : IIntegrationEvent
    {
        Published.Add((topic, @event));
        return Task.CompletedTask;
    }
}
