using Microsoft.EntityFrameworkCore;
using Zrnko.Catalog.Api.Data;
using Zrnko.Catalog.Api.Images;
using Zrnko.Catalog.Api.Stock;

namespace Zrnko.Catalog.Api.Features.Products;

public static class GetProduct
{
    public static IEndpointRouteBuilder MapGetProduct(this IEndpointRouteBuilder api)
    {
        api.MapGet("/products/{slug}", HandleAsync).WithTags("Products");
        return api;
    }

    private static async Task<IResult> HandleAsync(
        string slug,
        CatalogDbContext db,
        WarehouseClient warehouse,
        ProductImages images,
        CancellationToken cancellationToken)
    {
        var product = await db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Slug == slug, cancellationToken);

        if (product is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Produkt sa nenašiel",
                detail: $"Produkt '{slug}' v katalógu neexistuje.");
        }

        var stock = await warehouse.GetStockAsync(cancellationToken);
        return TypedResults.Ok(product.ToDetail(images.UrlFor(product.ImageFileName), stock.IsInStock(product.Id)));
    }
}
