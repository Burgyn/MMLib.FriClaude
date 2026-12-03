using Zrnko.Orders.Api.Domain;

namespace Zrnko.Orders.Api.Features.PlaceOrder;

public abstract record PlaceOrderResult
{
    public sealed record Placed(Order Order) : PlaceOrderResult;

    public sealed record Invalid(Dictionary<string, string[]> Errors) : PlaceOrderResult;

    public sealed record OutOfStock : PlaceOrderResult;

    public sealed record Unavailable(string Service) : PlaceOrderResult;
}
