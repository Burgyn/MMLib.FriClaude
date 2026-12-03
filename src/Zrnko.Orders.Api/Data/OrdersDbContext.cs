using Microsoft.EntityFrameworkCore;
using Zrnko.Orders.Api.Domain;

namespace Zrnko.Orders.Api.Data;

public sealed class OrdersDbContext(DbContextOptions<OrdersDbContext> options) : DbContext(options)
{
    public const string OrderNumberSequence = "OrderNumbers";

    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasSequence<long>(OrderNumberSequence);

        modelBuilder.Entity<Order>(order =>
        {
            order.Property(o => o.OrderNumber).HasMaxLength(32);
            order.Property(o => o.CustomerEmail).HasMaxLength(256);
            order.Property(o => o.CustomerName).HasMaxLength(128);
            order.Property(o => o.Status).HasConversion<string>().HasMaxLength(32);
            order.Property(o => o.Subtotal).HasPrecision(10, 2);
            order.Property(o => o.Shipping).HasPrecision(10, 2);
            order.Property(o => o.Total).HasPrecision(10, 2);
            order.HasIndex(o => o.OrderNumber).IsUnique();
            order.HasIndex(o => o.CustomerEmail);
            order.HasIndex(o => o.PlacedAt);

            order.ComplexProperty(o => o.Address, address =>
            {
                address.Property(a => a.Street).HasMaxLength(256);
                address.Property(a => a.City).HasMaxLength(128);
                address.Property(a => a.Zip).HasMaxLength(16);
            });

            order.ComplexCollection(o => o.Items, items => items.ToJson());
        });
    }
}
