using Microsoft.EntityFrameworkCore;

namespace NotificationService.Infrastructure.Persistence;

public sealed class NotificationDbContext(DbContextOptions<NotificationDbContext> options)
    : DbContext(options)
{
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OutboxMessage>(b =>
        {
            b.ToTable("outbox_messages");
            b.HasKey(m => m.Id);
            b.Property(m => m.Id).ValueGeneratedNever();
            b.Property(m => m.RecipientEmail).HasColumnName("recipient_email").HasMaxLength(320);
            b.Property(m => m.Subject).HasColumnName("subject").HasMaxLength(255);
            b.Property(m => m.Body).HasColumnName("body");
            b.Property(m => m.NotificationType).HasColumnName("notification_type").HasMaxLength(100);
            b.Property(m => m.CreatedAt).HasColumnName("created_at");
            b.Property(m => m.ProcessedAt).HasColumnName("processed_at");
            b.Property(m => m.IsSent).HasColumnName("is_sent").HasDefaultValue(false);
            b.Property(m => m.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(255);
            b.HasIndex(m => m.IdempotencyKey).IsUnique().HasFilter("idempotency_key IS NOT NULL");
            b.HasIndex(m => m.IsSent);
        });
    }
}
