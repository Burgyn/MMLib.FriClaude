using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Zrnko.Invoicing.Api.Data;
using Zrnko.Invoicing.Api.Storage;

namespace Zrnko.Invoicing.Api.Features.Invoices;

public sealed record InvoiceResponse(Guid Id, string InvoiceNumber, decimal Total, string PdfUrl, DateTimeOffset IssuedAt);

public static class InvoiceEndpoints
{
    public static IEndpointRouteBuilder MapInvoices(this IEndpointRouteBuilder api)
    {
        api.MapGet("/by-order/{orderId:guid}", GetByOrderAsync).WithTags("Invoices");
        api.MapGet("/{id:guid}/pdf", GetPdfAsync).WithTags("Invoices");
        return api;
    }

    private static async Task<IResult> GetByOrderAsync(
        Guid orderId,
        InvoicingDbContext db,
        IOptions<InvoicingOptions> options,
        CancellationToken cancellationToken)
    {
        var invoice = await db.Invoices.AsNoTracking().FirstOrDefaultAsync(i => i.OrderId == orderId, cancellationToken);

        return invoice is null
            ? NotFound()
            : TypedResults.Ok(new InvoiceResponse(invoice.Id, invoice.InvoiceNumber, invoice.Total, options.Value.PdfUrlFor(invoice.Id), invoice.IssuedAt));
    }

    private static async Task<IResult> GetPdfAsync(
        Guid id,
        InvoicingDbContext db,
        IInvoiceStorage storage,
        CancellationToken cancellationToken)
    {
        var invoice = await db.Invoices.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        if (invoice is null)
        {
            return NotFound();
        }

        var pdf = await storage.OpenAsync(invoice.PdfBlobName, cancellationToken);
        return pdf is null
            ? NotFound()
            : TypedResults.File(pdf, "application/pdf", $"{invoice.InvoiceNumber}.pdf");
    }

    private static IResult NotFound() =>
        TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, title: "Faktúra sa nenašla");
}
