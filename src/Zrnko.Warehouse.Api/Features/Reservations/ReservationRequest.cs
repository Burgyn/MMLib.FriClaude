namespace Zrnko.Warehouse.Api.Features.Reservations;

public sealed record ReservationRequest(Guid OrderId, IReadOnlyList<ReservationLineRequest> Lines)
{
    public Dictionary<string, string[]> Validate()
    {
        var errors = new Dictionary<string, string[]>();

        if (OrderId == Guid.Empty)
        {
            errors[nameof(OrderId)] = ["Chýba identifikátor objednávky."];
        }

        if (Lines is not { Count: > 0 })
        {
            errors[nameof(Lines)] = ["Rezervácia musí obsahovať aspoň jednu položku."];
        }
        else if (Lines.Any(line => line.Quantity <= 0))
        {
            errors[nameof(Lines)] = ["Množstvo musí byť kladné."];
        }

        return errors;
    }
}

public sealed record ReservationLineRequest(Guid ProductId, int Quantity);

public sealed record ReservationResponse(Guid OrderId, DateTimeOffset ReservedAt);
