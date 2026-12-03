using Microsoft.EntityFrameworkCore;
using Zrnko.Catalog.Api.Data;

namespace Zrnko.Catalog.Api.Features.Categories;

public sealed record CategoryResponse(Guid Id, string Slug, string Name, string Description);

public static class ListCategories
{
    public static IEndpointRouteBuilder MapListCategories(this IEndpointRouteBuilder api)
    {
        api.MapGet("/categories", HandleAsync).WithTags("Categories");
        return api;
    }

    private static async Task<IResult> HandleAsync(CatalogDbContext db, CancellationToken cancellationToken)
    {
        var categories = await db.Categories
            .AsNoTracking()
            .OrderBy(c => c.SortOrder)
            .Select(c => new CategoryResponse(c.Id, c.Slug, c.Name, c.Description))
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(categories);
    }
}
