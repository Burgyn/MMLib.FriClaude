using Zrnko.Contracts;
using Zrnko.Warehouse.Api.Data;

namespace Zrnko.Warehouse.Tests;

public sealed class StockLevelsTests
{
    [Fact]
    public void Limited_geisha_starts_sold_out() =>
        Assert.Equal(0, StockLevels.InitialFor(SeedProducts.PanamaGeisha));

    [Fact]
    public void Every_other_product_starts_in_stock() =>
        Assert.All(SeedProducts.All.Where(p => p != SeedProducts.PanamaGeisha), p => Assert.True(StockLevels.InitialFor(p) > 0));
}
