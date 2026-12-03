using Microsoft.EntityFrameworkCore;
using Zrnko.Orders.Api.Data;

namespace Zrnko.Orders.Api.Features.ListOrders;

public sealed record OrderSummaryResponse(Guid Id, string OrderNumber, string Status, int ItemCount, decimal Total, DateTimeOffset PlacedAt);

public static class ListOrdersEndpoint
{
    public static IEndpointRouteBuilder MapListOrders(this IEndpointRouteBuilder api)
    {
        api.MapGet("/", HandleAsync).WithTags("Orders");
        return api;
    }

    private static async Task<IResult> HandleAsync(string? email, OrdersDbContext db, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["email"] = ["Zadajte e-mail zákazníka."],
            });
        }

        var normalized = email.Trim().ToLowerInvariant();
        var orders = await db.Orders
            .AsNoTracking()
            .Where(o => o.CustomerEmail == normalized)
            .OrderByDescending(o => o.PlacedAt)
            .ToListAsync(cancellationToken);

        var response = orders
            .Select(o => new OrderSummaryResponse(o.Id, o.OrderNumber, o.Status.ToString(), o.Items.Sum(i => i.Quantity), o.Total, o.PlacedAt))
            .ToList();

        return TypedResults.Ok(response);
    }
}
