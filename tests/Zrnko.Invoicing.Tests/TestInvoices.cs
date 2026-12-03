using Zrnko.Contracts;
using Zrnko.Invoicing.Api.Domain;

namespace Zrnko.Invoicing.Tests;

internal static class TestInvoices
{
    public static OrderPlaced Order() =>
        new(Guid.NewGuid(),
            Guid.NewGuid(),
            "ZR-2026-000007",
            "jana.novakova@example.com",
            "Jana Nováková",
            [
                new OrderLine(SeedProducts.KenaNyeri.Id, "ZR-FIL-002", "Keňa Nyeri AA", 1, 17.50m),
                new OrderLine(SeedProducts.EarlGrey.Id, "ZR-TEA-002", "Earl Grey s bergamotom", 2, 7.90m),
            ],
            37.20m,
            new DateTimeOffset(2026, 12, 3, 9, 30, 0, TimeSpan.Zero));

    public static Invoice Invoice() =>
        new()
        {
            Id = Guid.NewGuid(),
            InvoiceNumber = "FA-2026-00007",
            OrderId = Guid.NewGuid(),
            OrderNumber = "ZR-2026-000007",
            CustomerName = "Jana Nováková",
            CustomerEmail = "jana.novakova@example.com",
            Lines = [new InvoiceLine("ZR-FIL-002", "Keňa Nyeri AA", 1, 17.50m), new InvoiceLine("ZR-TEA-002", "Earl Grey s bergamotom", 2, 7.90m)],
            Total = 37.20m,
            IssuedAt = new DateTimeOffset(2026, 12, 3, 9, 30, 0, TimeSpan.Zero),
        };
}
