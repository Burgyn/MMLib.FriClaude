namespace Zrnko.Orders.Api.Features.PlaceOrder;

public static class PlaceOrderEndpoint
{
    public static IEndpointRouteBuilder MapPlaceOrder(this IEndpointRouteBuilder api)
    {
        api.MapPost("/", HandleAsync).WithTags("Orders");
        return api;
    }

    private static async Task<IResult> HandleAsync(
        PlaceOrderRequest request,
        PlaceOrderHandler handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request, cancellationToken);

        return result switch
        {
            PlaceOrderResult.Placed placed => TypedResults.Created($"/api/orders/{placed.Order.Id}", OrderResponse.From(placed.Order)),
            PlaceOrderResult.Invalid invalid => TypedResults.ValidationProblem(invalid.Errors),
            PlaceOrderResult.OutOfStock => TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Tovar nie je na sklade",
                detail: "Niektoré položky z košíka už nie sú na sklade v požadovanom množstve."),
            PlaceOrderResult.Unavailable unavailable => TypedResults.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Objednávku sa nepodarilo dokončiť",
                detail: $"Služba '{unavailable.Service}' momentálne neodpovedá. Skúste to prosím o chvíľu."),
            _ => throw new InvalidOperationException($"Unexpected result {result.GetType().Name}."),
        };
    }
}
