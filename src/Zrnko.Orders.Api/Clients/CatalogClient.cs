using Polly;

namespace Zrnko.Orders.Api.Clients;

public sealed record CatalogProduct(Guid Id, string Sku, string Name, decimal Price);

public interface ICatalogClient
{
    Task<IReadOnlyDictionary<Guid, CatalogProduct>> GetProductsAsync(CancellationToken cancellationToken);
}

public sealed class CatalogClient(HttpClient http) : ICatalogClient
{
    public async Task<IReadOnlyDictionary<Guid, CatalogProduct>> GetProductsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var products = await http.GetFromJsonAsync<List<CatalogProduct>>("/api/catalog/products", cancellationToken) ?? [];
            return products.ToDictionary(product => product.Id);
        }
        catch (Exception exception) when (exception is HttpRequestException or ExecutionRejectedException)
        {
            throw new ServiceUnavailableException("catalog", exception);
        }
    }
}
