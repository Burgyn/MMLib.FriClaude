namespace Zrnko.Loyalty.Api.Data;

public sealed class LoyaltyAccount
{
    public required string Email { get; init; }
    public int Points { get; private set; }
    public List<PointsEntry> History { get; init; } = [];

    public void Award(PointsEntry entry)
    {
        History.Add(entry);
        Points += entry.Points;
    }
}

public sealed class PointsEntry
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid EventId { get; init; }
    public required string OrderNumber { get; init; }
    public int Points { get; init; }
    public DateTimeOffset At { get; init; }
}
