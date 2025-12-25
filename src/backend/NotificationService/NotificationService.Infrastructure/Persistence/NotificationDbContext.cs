using Microsoft.EntityFrameworkCore;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Enums;

namespace NotificationService.Infrastructure.Persistence;

/// <summary>
/// Database context for notification records.
/// </summary>
public sealed class NotificationDbContext : DbContext
{
    public NotificationDbContext(DbContextOptions<NotificationDbContext> options)
        : base(options)
    {
    }

    public DbSet<EmailNotification> EmailNotifications => Set<EmailNotification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<EmailNotification>(entity =>
        {
            entity.ToTable("email_notifications");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.RecipientEmail).HasColumnName("recipient_email").HasMaxLength(255).IsRequired();
            entity.Property(e => e.RecipientName).HasColumnName("recipient_name").HasMaxLength(255);
            entity.Property(e => e.Subject).HasColumnName("subject").HasMaxLength(500).IsRequired();
            entity.Property(e => e.EmailType).HasColumnName("email_type")
                .HasConversion(v => v.ToString(), v => Enum.Parse<EmailType>(v))
                .HasMaxLength(50);
            entity.Property(e => e.TemplateId).HasColumnName("template_id").HasMaxLength(100).IsRequired();
            entity.Property(e => e.TemplateData).HasColumnName("template_data").HasColumnType("jsonb");
            entity.Property(e => e.Status).HasColumnName("status")
                .HasConversion(v => v.ToString(), v => Enum.Parse<EmailStatus>(v))
                .HasMaxLength(50);
            entity.Property(e => e.ErrorMessage).HasColumnName("error_message").HasMaxLength(2000);
            entity.Property(e => e.ExternalMessageId).HasColumnName("external_message_id").HasMaxLength(255);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").IsRequired();
            entity.Property(e => e.SentAt).HasColumnName("sent_at");
            entity.Property(e => e.AttemptCount).HasColumnName("attempt_count").HasDefaultValue(0);
            entity.Property(e => e.OrderId).HasColumnName("order_id");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            // Indexes
            entity.HasIndex(e => e.OrderId).HasDatabaseName("ix_email_notifications_order_id");
            entity.HasIndex(e => e.RecipientEmail).HasDatabaseName("ix_email_notifications_recipient");
            entity.HasIndex(e => e.CreatedAt).HasDatabaseName("ix_email_notifications_created_at");
        });
    }
}
