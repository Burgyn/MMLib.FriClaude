using Zrnko.Contracts;

namespace Zrnko.Warehouse.Api.Data;

public static class StockLevels
{
    public static int InitialFor(SeedProduct product) => product switch
    {
        _ when product == SeedProducts.PanamaGeisha => 0,
        { CategorySlug: SeedProducts.Categories.Equipment } => 40,
        _ => 250,
    };
}
