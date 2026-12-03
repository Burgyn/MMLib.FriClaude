using Microsoft.EntityFrameworkCore;

namespace Zrnko.Warehouse.Api.Data;

public sealed class WarehouseDbContext(DbContextOptions<WarehouseDbContext> options) : DbContext(options)
{
    public DbSet<StockItem> Stock => Set<StockItem>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StockItem>(stock =>
        {
            stock.ToTable("Stock");
            stock.HasKey(s => s.ProductId);
            stock.Property(s => s.Sku).HasMaxLength(32);
            stock.HasIndex(s => s.Sku).IsUnique();
        });

        modelBuilder.Entity<Reservation>(reservation =>
        {
            reservation.HasKey(r => r.OrderId);
            reservation.ComplexCollection(r => r.Lines, lines => lines.ToJson());
        });
    }
}
