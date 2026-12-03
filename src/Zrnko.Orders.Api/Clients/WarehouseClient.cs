using System.Net;
using Polly;

namespace Zrnko.Orders.Api.Clients;

public sealed record StockRequest(Guid ProductId, int Quantity);

public enum ReservationOutcome
{
    Reserved,
    OutOfStock,
}

public interface IWarehouseClient
{
    Task<ReservationOutcome> ReserveAsync(Guid orderId, IReadOnlyList<StockRequest> lines, CancellationToken cancellationToken);
}

public sealed class WarehouseClient(HttpClient http) : IWarehouseClient
{
    public async Task<ReservationOutcome> ReserveAsync(Guid orderId, IReadOnlyList<StockRequest> lines, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.PostAsJsonAsync("/api/warehouse/reservations", new { orderId, lines }, cancellationToken);

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                return ReservationOutcome.OutOfStock;
            }

            response.EnsureSuccessStatusCode();
            return ReservationOutcome.Reserved;
        }
        catch (Exception exception) when (exception is HttpRequestException or ExecutionRejectedException)
        {
            throw new ServiceUnavailableException("warehouse", exception);
        }
    }
}
