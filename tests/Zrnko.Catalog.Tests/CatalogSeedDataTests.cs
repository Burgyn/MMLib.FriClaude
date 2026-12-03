using Zrnko.Catalog.Api.Data;
using Zrnko.Contracts;

namespace Zrnko.Catalog.Tests;

public sealed class CatalogSeedDataTests
{
    [Fact]
    public void Seeds_every_shared_product_exactly_once() =>
        Assert.Equal(
            SeedProducts.All.Select(p => p.Id).Order(),
            CatalogSeedData.Products.Select(p => p.Id).Order());

    [Fact]
    public void Seeds_four_categories_with_four_products_each()
    {
        var categories = CatalogSeedData.Categories;

        Assert.Equal(4, categories.Count);
        Assert.All(categories, category =>
            Assert.Equal(4, CatalogSeedData.Products.Count(p => p.CategoryId == category.Id)));
    }

    [Fact]
    public void Products_match_shared_sku_slug_and_category()
    {
        var categories = CatalogSeedData.Categories.ToDictionary(c => c.Id, c => c.Slug);

        Assert.All(CatalogSeedData.Products, product =>
        {
            var seed = SeedProducts.All.Single(p => p.Id == product.Id);
            Assert.Equal(seed.Sku, product.Sku);
            Assert.Equal(seed.Slug, product.Slug);
            Assert.Equal(seed.CategorySlug, categories[product.CategoryId]);
        });
    }

    [Fact]
    public void Every_product_has_an_illustration()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "SeedImages");

        Assert.All(CatalogSeedData.Products, product =>
            Assert.True(File.Exists(Path.Combine(folder, product.ImageFileName)), $"Missing {product.ImageFileName}"));
    }

    [Fact]
    public void Prices_are_positive_and_in_cents() =>
        Assert.All(CatalogSeedData.Products, product =>
        {
            Assert.True(product.Price > 0);
            Assert.Equal(product.Price, decimal.Round(product.Price, 2));
        });
}
