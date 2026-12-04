using System.Diagnostics;
using Zrnko.Contracts;
using Zrnko.Orders.Api.Clients;
using Zrnko.Orders.Api.Data;
using Zrnko.Orders.Api.Domain;
using Zrnko.ServiceDefaults.Messaging;
using ContractLine = Zrnko.Contracts.OrderLine;

namespace Zrnko.Orders.Api.Features.PlaceOrder;

public sealed partial class PlaceOrderHandler(
    OrdersDbContext db,
    ICatalogClient catalog,
    IWarehouseClient warehouse,
    IOrderNumberGenerator orderNumbers,
    IEventPublisher events,
    TimeProvider time,
    ILogger<PlaceOrderHandler> logger)
{
    public async Task<PlaceOrderResult> HandleAsync(PlaceOrderRequest request, CancellationToken cancellationToken)
    {
        var errors = request.Validate();
        if (errors.Count > 0)
        {
            return new PlaceOrderResult.Invalid(errors);
        }

        try
        {
            return await PlaceAsync(request, cancellationToken);
        }
        catch (ServiceUnavailableException exception)
        {
            LogDependencyUnavailable(exception, exception.Service);
            OrdersTelemetry.OrdersRejected.Add(1, new KeyValuePair<string, object?>("reason", "unavailable"));
            return new PlaceOrderResult.Unavailable(exception.Service);
        }
    }

    private async Task<PlaceOrderResult> PlaceAsync(PlaceOrderRequest request, CancellationToken cancellationToken)
    {
        var products = await catalog.GetProductsAsync(cancellationToken);
        var lines = request.Lines!;

        var unknown = lines.Where(line => !products.ContainsKey(line.ProductId)).ToList();
        if (unknown.Count > 0)
        {
            return new PlaceOrderResult.Invalid(new Dictionary<string, string[]>
            {
                ["lines"] = [$"Neznámy produkt: {string.Join(", ", unknown.Select(line => line.ProductId))}."],
            });
        }

        var orderId = Guid.CreateVersion7();
        var stockRequests = lines.Select(line => new StockRequest(line.ProductId, line.Quantity)).ToList();

        if (await warehouse.ReserveAsync(orderId, stockRequests, cancellationToken) == ReservationOutcome.OutOfStock)
        {
            OrdersTelemetry.OrdersRejected.Add(1, new KeyValuePair<string, object?>("reason", "out-of-stock"));
            return new PlaceOrderResult.OutOfStock();
        }

        var order = await CreateOrderAsync(orderId, request, products, cancellationToken);
        await PublishAsync(order, cancellationToken);

        OrdersTelemetry.OrdersPlaced.Add(1);
        Activity.Current?.SetTag(OrdersTelemetry.CustomerTag, OrdersTelemetry.PseudonymizeCustomer(order.CustomerEmail));
        OrdersTelemetry.OrderValue.Record((double)order.Total);
        LogOrderPlaced(order.OrderNumber, order.Total);

        return new PlaceOrderResult.Placed(order);
    }

    private async Task<Order> CreateOrderAsync(
        Guid orderId,
        PlaceOrderRequest request,
        IReadOnlyDictionary<Guid, CatalogProduct> products,
        CancellationToken cancellationToken)
    {
        var placedAt = time.GetUtcNow();
        var items = request.Lines!
            .Select(line =>
            {
                var product = products[line.ProductId];
                return new OrderItem(product.Id, product.Sku, product.Name, line.Quantity, product.Price);
            })
            .ToList();
        var totals = OrderPricing.Calculate(items);

        var order = new Order
        {
            Id = orderId,
            OrderNumber = await orderNumbers.NextAsync(placedAt, cancellationToken),
            CustomerEmail = request.CustomerEmail!.Trim().ToLowerInvariant(),
            CustomerName = request.CustomerName!.Trim(),
            Address = new ShippingAddress(request.Address!.Street!.Trim(), request.Address.City!.Trim(), request.Address.Zip!.Trim()),
            Items = items,
            Subtotal = totals.Subtotal,
            Shipping = totals.Shipping,
            Total = totals.Total,
            PlacedAt = placedAt,
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);

        return order;
    }

    private Task PublishAsync(Order order, CancellationToken cancellationToken)
    {
        var @event = new OrderPlaced(
            Guid.CreateVersion7(),
            order.Id,
            order.OrderNumber,
            order.CustomerEmail,
            order.CustomerName,
            order.Items.Select(item => new ContractLine(item.ProductId, item.Sku, item.Name, item.Quantity, item.UnitPrice)).ToList(),
            order.Total,
            order.PlacedAt);

        return events.PublishAsync(Topics.Orders, @event, cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Order {OrderNumber} placed, total {Total} EUR")]
    private partial void LogOrderPlaced(string orderNumber, decimal total);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Order could not be placed, {Service} is unavailable")]
    private partial void LogDependencyUnavailable(Exception exception, string service);
}
