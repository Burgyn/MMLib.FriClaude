using Microsoft.EntityFrameworkCore;
using Zrnko.Orders.Api.Clients;
using Zrnko.Orders.Api.Data;

namespace Zrnko.Orders.Api.Features.GetOrder;

public static class GetOrderEndpoint
{
    public static IEndpointRouteBuilder MapGetOrder(this IEndpointRouteBuilder api)
    {
        api.MapGet("/{id:guid}", HandleAsync).WithTags("Orders");
        return api;
    }

    private static async Task<IResult> HandleAsync(
        Guid id,
        OrdersDbContext db,
        InvoicingClient invoicing,
        CancellationToken cancellationToken)
    {
        var order = await db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
        if (order is null)
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: "Objednávka sa nenašla");
        }

        var invoice = await invoicing.FindByOrderAsync(id, cancellationToken);

        return TypedResults.Ok(OrderResponse.From(order) with
        {
            InvoiceNumber = invoice?.InvoiceNumber,
            InvoiceUrl = invoice?.PdfUrl,
        });
    }
}
