namespace Zrnko.Notifications.Worker.Data;

public sealed class SentEmail
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public Guid EventId { get; init; }
    public required string Recipient { get; init; }
    public required string Subject { get; init; }
    public required string Body { get; init; }
    public DateTimeOffset SentAt { get; init; }
}
