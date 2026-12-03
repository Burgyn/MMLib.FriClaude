using Microsoft.EntityFrameworkCore;

namespace Zrnko.Notifications.Worker.Data;

public sealed class NotificationsDbContext(DbContextOptions<NotificationsDbContext> options) : DbContext(options)
{
    public DbSet<SentEmail> SentEmails => Set<SentEmail>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<SentEmail>(email =>
        {
            email.Property(e => e.Recipient).HasMaxLength(256);
            email.Property(e => e.Subject).HasMaxLength(256);
            email.HasIndex(e => e.EventId).IsUnique();
            email.HasIndex(e => e.Recipient);
        });
}
