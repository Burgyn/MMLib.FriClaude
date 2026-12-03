using Zrnko.Contracts;

namespace Zrnko.Notifications.Tests;

internal static class TestEvents
{
    public static OrderPlaced Order() =>
        new(Guid.NewGuid(), Guid.NewGuid(), "ZR-2026-000007", "jana.novakova@example.com", "Jana Nováková",
            [new OrderLine(SeedProducts.EarlGrey.Id, "ZR-TEA-002", "Earl Grey s bergamotom", 2, 7.90m)],
            19.70m, DateTimeOffset.UtcNow);

    public static InvoiceIssued Invoice() =>
        new(Guid.NewGuid(), Guid.NewGuid(), "FA-2026-00007", Guid.NewGuid(), "ZR-2026-000007",
            "jana.novakova@example.com", 19.70m, "https://zrnko.example/api/invoices/1/pdf", DateTimeOffset.UtcNow);
}
