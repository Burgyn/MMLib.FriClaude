using Microsoft.EntityFrameworkCore;

namespace Zrnko.Catalog.Api.Data;

public static class CatalogSeeder
{
    public static async Task SeedAsync(CatalogDbContext db, CancellationToken cancellationToken)
    {
        var categoryIds = await db.Categories.Select(c => c.Id).ToListAsync(cancellationToken);
        db.Categories.AddRange(CatalogSeedData.Categories.Where(c => !categoryIds.Contains(c.Id)));

        var productIds = await db.Products.Select(p => p.Id).ToListAsync(cancellationToken);
        db.Products.AddRange(CatalogSeedData.Products.Where(p => !productIds.Contains(p.Id)));

        await db.SaveChangesAsync(cancellationToken);
    }
}
