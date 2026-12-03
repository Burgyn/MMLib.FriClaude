using Microsoft.EntityFrameworkCore;
using Zrnko.Invoicing.Api.Domain;

namespace Zrnko.Invoicing.Api.Data;

public sealed class InvoicingDbContext(DbContextOptions<InvoicingDbContext> options) : DbContext(options)
{
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceCounter> InvoiceCounters => Set<InvoiceCounter>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Invoice>(invoice =>
        {
            invoice.Property(i => i.InvoiceNumber).HasMaxLength(32);
            invoice.Property(i => i.OrderNumber).HasMaxLength(32);
            invoice.Property(i => i.CustomerName).HasMaxLength(128);
            invoice.Property(i => i.CustomerEmail).HasMaxLength(256);
            invoice.Property(i => i.Total).HasPrecision(10, 2);
            invoice.HasIndex(i => i.InvoiceNumber).IsUnique();
            invoice.HasIndex(i => i.OrderId).IsUnique();
            invoice.ComplexCollection(i => i.Lines, lines => lines.ToJson());
        });

        modelBuilder.Entity<InvoiceCounter>(counter =>
        {
            counter.HasKey(c => c.Year);
            counter.Property(c => c.Year).ValueGeneratedNever();
        });
    }
}
