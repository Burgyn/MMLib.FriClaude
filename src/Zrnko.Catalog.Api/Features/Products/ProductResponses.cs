using Zrnko.Catalog.Api.Data;

namespace Zrnko.Catalog.Api.Features.Products;

public sealed record ProductSummaryResponse(
    Guid Id,
    string Sku,
    string Slug,
    string Name,
    string ShortDescription,
    decimal Price,
    string CategorySlug,
    string ImageUrl,
    string? Origin,
    string? RoastLevel,
    IReadOnlyList<string> TastingNotes,
    int? WeightGrams,
    bool InStock);

public sealed record ProductDetailResponse(
    Guid Id,
    string Sku,
    string Slug,
    string Name,
    string ShortDescription,
    string Description,
    decimal Price,
    string CategorySlug,
    string CategoryName,
    string ImageUrl,
    string? Origin,
    string? RoastLevel,
    IReadOnlyList<string> TastingNotes,
    int? WeightGrams,
    bool InStock);

public static class ProductMapping
{
    public static ProductSummaryResponse ToSummary(this Product product, string imageUrl, bool inStock) =>
        new(product.Id, product.Sku, product.Slug, product.Name, product.ShortDescription, product.Price,
            product.Category!.Slug, imageUrl, product.Origin, product.RoastLevel, product.TastingNotes,
            product.WeightGrams, inStock);

    public static ProductDetailResponse ToDetail(this Product product, string imageUrl, bool inStock) =>
        new(product.Id, product.Sku, product.Slug, product.Name, product.ShortDescription, product.Description,
            product.Price, product.Category!.Slug, product.Category.Name, imageUrl, product.Origin, product.RoastLevel,
            product.TastingNotes, product.WeightGrams, inStock);
}
