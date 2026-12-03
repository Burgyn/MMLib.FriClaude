using Microsoft.EntityFrameworkCore;
using Zrnko.Orders.Api.Data;

namespace Zrnko.Orders.Api.Features.Sales;

public sealed record SaleResponse(string OrderNumber, DateTimeOffset PlacedAt, string CustomerEmail, int ItemCount, decimal Subtotal, decimal Shipping, decimal Total);

public static class DailySalesEndpoint
{
    public static IEndpointRouteBuilder MapDailySales(this IEndpointRouteBuilder api)
    {
        api.MapGet("/sales", HandleAsync).WithTags("Reports");
        return api;
    }

    private static async Task<IResult> HandleAsync(DateOnly date, OrdersDbContext db, CancellationToken cancellationToken)
    {
        var from = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var to = from.AddDays(1);

        var orders = await db.Orders
            .AsNoTracking()
            .Where(o => o.PlacedAt >= from && o.PlacedAt < to)
            .OrderBy(o => o.PlacedAt)
            .ToListAsync(cancellationToken);

        var sales = orders
            .Select(o => new SaleResponse(o.OrderNumber, o.PlacedAt, o.CustomerEmail, o.Items.Sum(i => i.Quantity), o.Subtotal, o.Shipping, o.Total))
            .ToList();

        return TypedResults.Ok(sales);
    }
}
