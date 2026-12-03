using Zrnko.Catalog.Api.Data;
using Zrnko.Catalog.Api.Features.Products;
using Zrnko.Contracts;

namespace Zrnko.Catalog.Tests;

public sealed class ProductSearchTests
{
    private static readonly Product Ethiopia = CatalogSeedData.Products.Single(p => p.Id == SeedProducts.EtiopiaYirgacheffe.Id);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Empty_query_matches_everything(string? query) =>
        Assert.True(ProductSearch.Matches(Ethiopia, query));

    [Theory]
    [InlineData("etiópia")]
    [InlineData("ETIOPIA")]
    [InlineData("jazmin")]
    [InlineData("Yirgacheffe")]
    public void Matches_name_origin_and_notes_ignoring_case_and_diacritics(string query) =>
        Assert.True(ProductSearch.Matches(Ethiopia, query));

    [Fact]
    public void Does_not_match_unrelated_term() =>
        Assert.False(ProductSearch.Matches(Ethiopia, "mlynček"));
}
