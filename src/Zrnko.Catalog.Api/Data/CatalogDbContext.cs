using Microsoft.EntityFrameworkCore;

namespace Zrnko.Catalog.Api.Data;

public sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>(category =>
        {
            category.Property(c => c.Slug).HasMaxLength(64);
            category.Property(c => c.Name).HasMaxLength(128);
            category.Property(c => c.Description).HasMaxLength(512);
            category.HasIndex(c => c.Slug).IsUnique();
        });

        modelBuilder.Entity<Product>(product =>
        {
            product.Property(p => p.Sku).HasMaxLength(32);
            product.Property(p => p.Slug).HasMaxLength(128);
            product.Property(p => p.Name).HasMaxLength(128);
            product.Property(p => p.ShortDescription).HasMaxLength(512);
            product.Property(p => p.Origin).HasMaxLength(128);
            product.Property(p => p.RoastLevel).HasMaxLength(64);
            product.Property(p => p.ImageFileName).HasMaxLength(128);
            product.Property(p => p.Price).HasPrecision(10, 2);
            product.HasIndex(p => p.Slug).IsUnique();
            product.HasIndex(p => p.Sku).IsUnique();
            product.HasOne(p => p.Category).WithMany().HasForeignKey(p => p.CategoryId);
        });
    }
}
