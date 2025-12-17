using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderService.Domain.Enums;
using OrderService.Infrastructure.ReadModels;

namespace OrderService.Infrastructure.Data;

/// <summary>
/// EF Core configuration for OrderReadModel (order_read_models table).
/// </summary>
public sealed class OrderReadModelConfiguration : IEntityTypeConfiguration<OrderReadModel>
{
    public void Configure(EntityTypeBuilder<OrderReadModel> builder)
    {
        builder.ToTable("order_read_models");

        // Primary key
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id)
            .HasColumnName("id")
            .ValueGeneratedNever(); // Order ID is set from domain event

        // Core order data
        builder.Property(e => e.UserId)
            .HasColumnName("user_id");

        builder.Property(e => e.LeadSheetId)
            .HasColumnName("leadsheet_id")
            .IsRequired();

        builder.Property(e => e.Price)
            .HasColumnName("price")
            .HasColumnType("decimal(10,2)")
            .IsRequired();

        builder.Property(e => e.Currency)
            .HasColumnName("currency")
            .HasMaxLength(3)
            .HasDefaultValue("USD")
            .IsRequired();

        builder.Property(e => e.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(e => e.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.Property(e => e.CompletedAt)
            .HasColumnName("completed_at");

        builder.Property(e => e.FailureReason)
            .HasColumnName("failure_reason")
            .HasMaxLength(500);

        // Email delivery details
        builder.Property(e => e.UserEmail)
            .HasColumnName("user_email")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(e => e.UserFullName)
            .HasColumnName("user_full_name")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(e => e.IsAnonymousUser)
            .HasColumnName("is_anonymous_user")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(e => e.LeadSheetTitle)
            .HasColumnName("leadsheet_title")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(e => e.LeadSheetComposer)
            .HasColumnName("leadsheet_composer")
            .HasMaxLength(255);

        // File delivery details
        builder.Property(e => e.DeliveryFileId)
            .HasColumnName("delivery_file_id");

        builder.Property(e => e.DeliveryFileUrl)
            .HasColumnName("delivery_file_url")
            .HasMaxLength(1000);

        builder.Property(e => e.DeliveryFileExpiresAt)
            .HasColumnName("delivery_file_expires_at");

        // Email delivery tracking
        builder.Property(e => e.EmailSent)
            .HasColumnName("email_sent")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(e => e.EmailSentAt)
            .HasColumnName("email_sent_at");

        builder.Property(e => e.EmailDeliveryAttempts)
            .HasColumnName("email_delivery_attempts")
            .HasDefaultValue(0)
            .IsRequired();

        // Indexes
        builder.HasIndex(e => e.UserId)
            .HasDatabaseName("idx_order_read_models_user_id");

        builder.HasIndex(e => e.Status)
            .HasDatabaseName("idx_order_read_models_status");

        builder.HasIndex(e => e.CreatedAt)
            .HasDatabaseName("idx_order_read_models_created_at")
            .IsDescending();

        builder.HasIndex(e => e.LeadSheetId)
            .HasDatabaseName("idx_order_read_models_leadsheet_id");

        builder.HasIndex(e => e.UserEmail)
            .HasDatabaseName("idx_order_read_models_user_email");

        // Partial index for unsent emails (background job optimization)
        builder.HasIndex(e => e.EmailSent)
            .HasDatabaseName("idx_order_read_models_email_sent")
            .HasFilter("email_sent = false AND status = 'Completed'");
    }
}
