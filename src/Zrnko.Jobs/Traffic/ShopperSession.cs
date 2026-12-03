using System.Net;
using Microsoft.Extensions.Options;
using Zrnko.Jobs.Api;

namespace Zrnko.Jobs.Traffic;

public sealed class ShopperSession(ZrnkoApiClient api, IOptions<TrafficOptions> options, TrafficStats stats)
{
    private static readonly string[] SearchTerms = ["čokoláda", "etiópia", "jazmín", "mlynček", "čaj", "kolumbia", "ovocie"];

    private readonly Random _random = Random.Shared;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var customer = SlovakCustomers.Pool[_random.Next(SlovakCustomers.Pool.Count)];
        var viewed = new List<Product>();

        var categories = await api.GetCategoriesAsync(cancellationToken);
        await ThinkAsync(cancellationToken);

        foreach (var category in _random.GetItems(categories.ToArray(), _random.Next(1, 3)).Distinct())
        {
            var products = await api.GetProductsAsync(category.Slug, null, cancellationToken);
            await ThinkAsync(cancellationToken);
            viewed.AddRange(await ViewDetailsAsync(products, cancellationToken));
        }

        if (_random.NextDouble() < 0.2)
        {
            var results = await api.GetProductsAsync(null, SearchTerms[_random.Next(SearchTerms.Length)], cancellationToken);
            viewed.AddRange(await ViewDetailsAsync(results, cancellationToken));
        }

        if (_random.NextDouble() < options.Value.OrderProbability)
        {
            await CheckoutAsync(customer, viewed, cancellationToken);
        }

        stats.SessionCompleted();
    }

    private async Task<IReadOnlyList<Product>> ViewDetailsAsync(IReadOnlyList<Product> products, CancellationToken cancellationToken)
    {
        if (products.Count == 0)
        {
            return [];
        }

        var details = new List<Product>();
        foreach (var product in _random.GetItems(products.ToArray(), _random.Next(1, 4)).DistinctBy(p => p.Id))
        {
            if (await api.GetProductAsync(product.Slug, cancellationToken) is { } detail)
            {
                details.Add(detail);
            }

            await ThinkAsync(cancellationToken);
        }

        return details;
    }

    private async Task CheckoutAsync(Customer customer, List<Product> viewed, CancellationToken cancellationToken)
    {
        var basket = viewed
            .Where(product => product.InStock)
            .DistinctBy(product => product.Id)
            .OrderBy(_ => _random.Next())
            .Take(_random.Next(1, 4))
            .Select(product => new OrderLineRequest(product.Id, _random.Next(1, 3)))
            .ToList();

        if (basket.Count == 0)
        {
            return;
        }

        var (status, order) = await api.PlaceOrderAsync(
            new PlaceOrderRequest(customer.Email, customer.Name, customer.Address, basket),
            cancellationToken);

        if (status != HttpStatusCode.Created || order is null)
        {
            stats.OrderRejected();
            return;
        }

        stats.OrderPlaced();
        await ThinkAsync(cancellationToken);
        await api.GetOrderAsync(order.Id, cancellationToken);

        if (_random.NextDouble() < 0.5)
        {
            await ThinkAsync(cancellationToken);
            await api.GetLoyaltyAsync(customer.Email, cancellationToken);
        }
    }

    private Task ThinkAsync(CancellationToken cancellationToken)
    {
        var milliseconds = _random.Next(300, 2_000) * options.Value.ThinkTimeScale;
        return Task.Delay(TimeSpan.FromMilliseconds(milliseconds), cancellationToken);
    }
}
