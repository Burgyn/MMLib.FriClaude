namespace Zrnko.Notifications.Worker.Features.Emails;

public static class EmailMask
{
    public static string Mask(string email)
    {
        var at = email.IndexOf('@', StringComparison.Ordinal);
        return at <= 0 ? "***" : $"{email[0]}***{email[at..]}";
    }
}
