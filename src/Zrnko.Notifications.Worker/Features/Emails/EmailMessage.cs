namespace Zrnko.Notifications.Worker.Features.Emails;

public sealed record EmailMessage(string Recipient, string Subject, string Body);
