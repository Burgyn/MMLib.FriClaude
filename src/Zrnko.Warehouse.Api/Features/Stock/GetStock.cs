using Microsoft.EntityFrameworkCore;
using Zrnko.Warehouse.Api.Data;

namespace Zrnko.Warehouse.Api.Features.Stock;

public sealed record StockLevelResponse(Guid ProductId, string Sku, int Available);

public static class GetStock
{
    public static IEndpointRouteBuilder MapGetStock(this IEndpointRouteBuilder api)
    {
        api.MapGet("/stock", HandleAsync).WithTags("Stock");
        return api;
    }

    private static async Task<IResult> HandleAsync(WarehouseDbContext db, CancellationToken cancellationToken)
    {
        var stock = await db.Stock
            .AsNoTracking()
            .OrderBy(s => s.Sku)
            .Select(s => new StockLevelResponse(s.ProductId, s.Sku, s.Available))
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(stock);
    }
}
