using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Zrnko.Warehouse.Api.Data;

namespace Zrnko.Warehouse.Api.Features.Reservations;

public static class CreateReservation
{
    public static IEndpointRouteBuilder MapCreateReservation(this IEndpointRouteBuilder api)
    {
        api.MapPost("/reservations", HandleAsync).WithTags("Reservations");
        return api;
    }

    private static async Task<Results<Ok<ReservationResponse>, ValidationProblem, ProblemHttpResult>> HandleAsync(
        ReservationRequest request,
        WarehouseDbContext db,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var errors = request.Validate();
        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var existing = await db.Reservations.AsNoTracking().FirstOrDefaultAsync(r => r.OrderId == request.OrderId, cancellationToken);
        if (existing is not null)
        {
            return TypedResults.Ok(new ReservationResponse(existing.OrderId, existing.ReservedAt));
        }

        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(() => ReserveAsync(request, db, time, cancellationToken));
    }

    private static async Task<Results<Ok<ReservationResponse>, ValidationProblem, ProblemHttpResult>> ReserveAsync(
        ReservationRequest request,
        WarehouseDbContext db,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var lines = request.Lines
            .GroupBy(line => line.ProductId)
            .Select(group => new ReservationLine(group.Key, group.Sum(line => line.Quantity)))
            .ToList();

        var unavailable = new List<Guid>();
        foreach (var line in lines)
        {
            var reserved = await db.Stock
                .Where(s => s.ProductId == line.ProductId && s.Available >= line.Quantity)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Available, x => x.Available - line.Quantity), cancellationToken);

            if (reserved == 0)
            {
                unavailable.Add(line.ProductId);
            }
        }

        if (unavailable.Count > 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            return TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Tovar nie je na sklade",
                detail: "Požadované množstvo niektorých položiek nie je k dispozícii.",
                extensions: new Dictionary<string, object?> { ["unavailableProductIds"] = unavailable });
        }

        var reservation = new Reservation { OrderId = request.OrderId, ReservedAt = time.GetUtcNow(), Lines = lines };
        db.Reservations.Add(reservation);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return TypedResults.Ok(new ReservationResponse(reservation.OrderId, reservation.ReservedAt));
    }
}
