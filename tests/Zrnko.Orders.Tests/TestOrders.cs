using Zrnko.Contracts;
using Zrnko.Orders.Api.Clients;
using Zrnko.Orders.Api.Features.PlaceOrder;

namespace Zrnko.Orders.Tests;

internal static class TestOrders
{
    public static readonly CatalogProduct Brazil = new(SeedProducts.BraziliaCerrado.Id, "ZR-ESP-001", "Brazília Cerrado", 12.90m);
    public static readonly CatalogProduct Grinder = new(SeedProducts.MlynchekKonus.Id, "ZR-EQP-001", "Ručný mlynček Kónus", 89.00m);

    public static PlaceOrderRequest ValidRequest() =>
        new("Jana.Novakova@Example.com",
            "Jana Nováková",
            new AddressRequest("Hlavná 12", "Žilina", "010 01"),
            [new OrderLineRequest(Brazil.Id, 2)]);
}
