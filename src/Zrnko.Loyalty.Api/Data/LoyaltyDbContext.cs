using Microsoft.EntityFrameworkCore;

namespace Zrnko.Loyalty.Api.Data;

public sealed class LoyaltyDbContext(DbContextOptions<LoyaltyDbContext> options) : DbContext(options)
{
    public DbSet<LoyaltyAccount> Accounts => Set<LoyaltyAccount>();
    public DbSet<PointsEntry> PointsEntries => Set<PointsEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LoyaltyAccount>(account =>
        {
            account.HasKey(a => a.Email);
            account.Property(a => a.Email).HasMaxLength(256);
            account.HasMany(a => a.History).WithOne().HasForeignKey("AccountEmail");
        });

        modelBuilder.Entity<PointsEntry>(entry =>
        {
            entry.Property(e => e.Id).ValueGeneratedNever();
            entry.Property(e => e.OrderNumber).HasMaxLength(32);
            entry.HasIndex(e => e.EventId).IsUnique();
        });
    }
}
