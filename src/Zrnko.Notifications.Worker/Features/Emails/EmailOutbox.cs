using Microsoft.EntityFrameworkCore;
using Zrnko.Notifications.Worker.Data;

namespace Zrnko.Notifications.Worker.Features.Emails;

public sealed partial class EmailOutbox(NotificationsDbContext db, TimeProvider time, ILogger<EmailOutbox> logger)
{
    public async Task SendAsync(Guid eventId, EmailMessage message, CancellationToken cancellationToken)
    {
        if (await db.SentEmails.AnyAsync(e => e.EventId == eventId, cancellationToken))
        {
            LogDuplicate(eventId);
            return;
        }

        db.SentEmails.Add(new SentEmail
        {
            EventId = eventId,
            Recipient = message.Recipient,
            Subject = message.Subject,
            Body = message.Body,
            SentAt = time.GetUtcNow(),
        });
        await db.SaveChangesAsync(cancellationToken);

        LogSent(message.Subject, EmailMask.Mask(message.Recipient));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "E-mail \"{Subject}\" sent to {Recipient}")]
    private partial void LogSent(string subject, string recipient);

    [LoggerMessage(Level = LogLevel.Information, Message = "Event {EventId} was already processed")]
    private partial void LogDuplicate(Guid eventId);
}
