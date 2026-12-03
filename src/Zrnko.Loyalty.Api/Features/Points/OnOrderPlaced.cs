using Microsoft.EntityFrameworkCore;
using Zrnko.Contracts;
using Zrnko.Loyalty.Api.Data;
using Zrnko.Loyalty.Api.Domain;
using Zrnko.ServiceDefaults.Messaging;

namespace Zrnko.Loyalty.Api.Features.Points;

public sealed partial class OnOrderPlaced(LoyaltyDbContext db, ILogger<OnOrderPlaced> logger) : IEventHandler<OrderPlaced>
{
    public async Task HandleAsync(OrderPlaced @event, CancellationToken cancellationToken)
    {
        if (await db.PointsEntries.AnyAsync(e => e.EventId == @event.EventId, cancellationToken))
        {
            LogDuplicate(@event.EventId);
            return;
        }

        var email = @event.CustomerEmail.Trim().ToLowerInvariant();
        var account = await db.Accounts.FirstOrDefaultAsync(a => a.Email == email, cancellationToken);
        if (account is null)
        {
            account = new LoyaltyAccount { Email = email };
            db.Accounts.Add(account);
        }

        var points = LoyaltyRules.PointsFor(@event.Total);
        account.Award(new PointsEntry
        {
            EventId = @event.EventId,
            OrderNumber = @event.OrderNumber,
            Points = points,
            At = @event.PlacedAt,
        });

        await db.SaveChangesAsync(cancellationToken);
        LogAwarded(points, @event.OrderNumber, account.Points, LoyaltyRules.TierFor(account.Points));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Awarded {Points} points for order {OrderNumber}, balance {Balance} ({Tier})")]
    private partial void LogAwarded(int points, string orderNumber, int balance, string tier);

    [LoggerMessage(Level = LogLevel.Information, Message = "Event {EventId} was already processed")]
    private partial void LogDuplicate(Guid eventId);
}
