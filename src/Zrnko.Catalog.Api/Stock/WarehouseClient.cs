using Polly;

namespace Zrnko.Catalog.Api.Stock;

public sealed partial class WarehouseClient(HttpClient http, ILogger<WarehouseClient> logger)
{
    private sealed record StockLevel(Guid ProductId, string Sku, int Available);

    public async Task<StockSnapshot> GetStockAsync(CancellationToken cancellationToken)
    {
        try
        {
            var levels = await http.GetFromJsonAsync<List<StockLevel>>("/api/warehouse/stock", cancellationToken) ?? [];
            return new StockSnapshot(levels.ToDictionary(level => level.ProductId, level => level.Available));
        }
        catch (Exception exception) when (exception is HttpRequestException or ExecutionRejectedException)
        {
            LogStockUnavailable(exception);
            return StockSnapshot.Unknown;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Warehouse stock is unavailable, products are shown as in stock")]
    private partial void LogStockUnavailable(Exception exception);
}
