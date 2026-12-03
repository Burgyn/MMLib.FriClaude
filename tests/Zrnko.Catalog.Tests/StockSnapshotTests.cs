using Zrnko.Catalog.Api.Stock;

namespace Zrnko.Catalog.Tests;

public sealed class StockSnapshotTests
{
    private static readonly Guid Available = Guid.NewGuid();
    private static readonly Guid SoldOut = Guid.NewGuid();

    [Fact]
    public void Reports_stock_from_warehouse_levels()
    {
        var snapshot = new StockSnapshot(new Dictionary<Guid, int> { [Available] = 3, [SoldOut] = 0 });

        Assert.True(snapshot.IsInStock(Available));
        Assert.False(snapshot.IsInStock(SoldOut));
        Assert.False(snapshot.IsInStock(Guid.NewGuid()));
    }

    [Fact]
    public void Unknown_stock_does_not_block_shopping() =>
        Assert.True(StockSnapshot.Unknown.IsInStock(SoldOut));
}
