namespace Zrnko.Warehouse.Api.Data;

public sealed class Reservation
{
    public Guid OrderId { get; init; }
    public DateTimeOffset ReservedAt { get; init; }
    public List<ReservationLine> Lines { get; init; } = [];
}

public sealed record ReservationLine(Guid ProductId, int Quantity);
