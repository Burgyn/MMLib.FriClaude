using System.Net;
using Polly;

namespace Zrnko.Orders.Api.Clients;

public sealed record InvoiceInfo(Guid Id, string InvoiceNumber, decimal Total, string PdfUrl, DateTimeOffset IssuedAt);

public sealed partial class InvoicingClient(HttpClient http, ILogger<InvoicingClient> logger)
{
    public async Task<InvoiceInfo?> FindByOrderAsync(Guid orderId, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.GetAsync($"/api/invoices/by-order/{orderId}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<InvoiceInfo>(cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or ExecutionRejectedException)
        {
            LogInvoiceLookupFailed(exception, orderId);
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Invoice lookup for order {OrderId} failed")]
    private partial void LogInvoiceLookupFailed(Exception exception, Guid orderId);
}
