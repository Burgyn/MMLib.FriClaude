using System.Net;
using System.Net.Http.Json;

namespace Zrnko.Jobs.Api;

public sealed class ZrnkoApiClient(HttpClient http)
{
    public async Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken cancellationToken) =>
        await http.GetFromJsonAsync<List<Category>>("/api/catalog/categories", cancellationToken) ?? [];

    public async Task<IReadOnlyList<Product>> GetProductsAsync(string? category, string? search, CancellationToken cancellationToken)
    {
        var query = new List<string>();
        if (category is not null)
        {
            query.Add($"category={Uri.EscapeDataString(category)}");
        }

        if (search is not null)
        {
            query.Add($"search={Uri.EscapeDataString(search)}");
        }

        var url = query.Count == 0 ? "/api/catalog/products" : $"/api/catalog/products?{string.Join('&', query)}";
        return await http.GetFromJsonAsync<List<Product>>(url, cancellationToken) ?? [];
    }

    public async Task<Product?> GetProductAsync(string slug, CancellationToken cancellationToken) =>
        await http.GetFromJsonAsync<Product>($"/api/catalog/products/{Uri.EscapeDataString(slug)}", cancellationToken);

    public async Task<(HttpStatusCode Status, PlacedOrder? Order)> PlaceOrderAsync(PlaceOrderRequest request, CancellationToken cancellationToken)
    {
        using var response = await http.PostAsJsonAsync("/api/orders", request, cancellationToken);
        var order = response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<PlacedOrder>(cancellationToken)
            : null;

        return (response.StatusCode, order);
    }

    public async Task GetOrderAsync(Guid id, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync($"/api/orders/{id}", cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task<LoyaltyAccount?> GetLoyaltyAsync(string email, CancellationToken cancellationToken) =>
        await http.GetFromJsonAsync<LoyaltyAccount>($"/api/loyalty/{Uri.EscapeDataString(email)}", cancellationToken);

    public async Task<IReadOnlyList<Sale>> GetSalesAsync(DateOnly date, CancellationToken cancellationToken) =>
        await http.GetFromJsonAsync<List<Sale>>($"/api/orders/sales?date={date:yyyy-MM-dd}", cancellationToken) ?? [];
}
