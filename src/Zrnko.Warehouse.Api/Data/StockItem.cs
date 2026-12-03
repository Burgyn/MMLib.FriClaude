namespace Zrnko.Warehouse.Api.Data;

public sealed class StockItem
{
    public Guid ProductId { get; init; }
    public required string Sku { get; init; }
    public int Available { get; set; }
    public int RestockLevel { get; init; }
}
