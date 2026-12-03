namespace Zrnko.Catalog.Api.Stock;

public sealed class StockSnapshot(IReadOnlyDictionary<Guid, int>? available)
{
    public static StockSnapshot Unknown { get; } = new(null);

    public bool IsInStock(Guid productId) =>
        available is null || (available.TryGetValue(productId, out var count) && count > 0);
}
