using Microsoft.EntityFrameworkCore;
using Zrnko.Contracts;

namespace Zrnko.Warehouse.Api.Data;

public static class WarehouseSeeder
{
    public static async Task SeedAsync(WarehouseDbContext db, CancellationToken cancellationToken)
    {
        var known = await db.Stock.Select(s => s.ProductId).ToListAsync(cancellationToken);

        var missing = SeedProducts.All
            .Where(product => !known.Contains(product.Id))
            .Select(product => new StockItem
            {
                ProductId = product.Id,
                Sku = product.Sku,
                Available = StockLevels.InitialFor(product),
                RestockLevel = StockLevels.InitialFor(product),
            });

        db.Stock.AddRange(missing);
        await db.SaveChangesAsync(cancellationToken);
    }
}
