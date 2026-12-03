using Microsoft.EntityFrameworkCore;
using Zrnko.Catalog.Api.Data;
using Zrnko.Catalog.Api.Images;
using Zrnko.Catalog.Api.Stock;

namespace Zrnko.Catalog.Api.Features.Products;

public static class ListProducts
{
    public static IEndpointRouteBuilder MapListProducts(this IEndpointRouteBuilder api)
    {
        api.MapGet("/products", HandleAsync).WithTags("Products");
        return api;
    }

    private static async Task<IResult> HandleAsync(
        string? category,
        string? search,
        CatalogDbContext db,
        WarehouseClient warehouse,
        ProductImages images,
        CancellationToken cancellationToken)
    {
        var products = await db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => category == null || p.Category!.Slug == category)
            .OrderBy(p => p.Category!.SortOrder)
            .ThenBy(p => p.Sku)
            .ToListAsync(cancellationToken);

        var matching = products.Where(p => ProductSearch.Matches(p, search)).ToList();
        var stock = await warehouse.GetStockAsync(cancellationToken);

        var response = matching
            .Select(p => p.ToSummary(images.UrlFor(p.ImageFileName), stock.IsInStock(p.Id)))
            .ToList();

        return TypedResults.Ok(response);
    }
}
