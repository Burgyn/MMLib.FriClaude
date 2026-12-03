using Microsoft.EntityFrameworkCore;
using Zrnko.Loyalty.Api.Data;
using Zrnko.Loyalty.Api.Domain;

namespace Zrnko.Loyalty.Api.Features.Accounts;

public sealed record PointsHistoryResponse(string OrderNumber, int Points, DateTimeOffset At);

public sealed record LoyaltyAccountResponse(string Email, int Points, string Tier, IReadOnlyList<PointsHistoryResponse> History);

public static class GetAccount
{
    public static IEndpointRouteBuilder MapGetAccount(this IEndpointRouteBuilder api)
    {
        api.MapGet("/{email}", HandleAsync).WithTags("Loyalty");
        return api;
    }

    private static async Task<IResult> HandleAsync(string email, LoyaltyDbContext db, CancellationToken cancellationToken)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var account = await db.Accounts
            .AsNoTracking()
            .Include(a => a.History)
            .FirstOrDefaultAsync(a => a.Email == normalized, cancellationToken);

        var points = account?.Points ?? 0;
        var history = account?.History
            .OrderByDescending(entry => entry.At)
            .Select(entry => new PointsHistoryResponse(entry.OrderNumber, entry.Points, entry.At))
            .ToList() ?? [];

        return TypedResults.Ok(new LoyaltyAccountResponse(normalized, points, LoyaltyRules.TierFor(points), history));
    }
}
