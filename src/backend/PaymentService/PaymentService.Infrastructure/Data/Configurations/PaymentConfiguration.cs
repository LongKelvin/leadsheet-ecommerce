using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PaymentService.Domain.Entities;
using PaymentService.Domain.Enums;
using PaymentService.Domain.ValueObjects;
using System.Text.Json;

namespace PaymentService.Infrastructure.Data.Configurations;

/// <summary>
/// EF Core configuration for Payment entity.
/// Maps domain model to database schema following PostgreSQL conventions.
/// </summary>
public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("payments");

        // Primary key
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id)
            .HasColumnName("id")
            .IsRequired();

        // Order relationship
        builder.Property(p => p.OrderId)
            .HasColumnName("order_id")
            .IsRequired();

        builder.HasIndex(p => p.OrderId)
            .HasDatabaseName("ix_payments_order_id")
            .IsUnique(); // Business rule: One payment per order

        // User relationship
        builder.Property(p => p.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.HasIndex(p => p.UserId)
            .HasDatabaseName("ix_payments_user_id");

        // Provider enum
        builder.Property(p => p.Provider)
            .HasColumnName("provider")
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.HasIndex(p => p.Provider)
            .HasDatabaseName("ix_payments_provider");

        // Provider payment ID (e.g., Stripe PaymentIntent ID)
        builder.Property(p => p.ProviderPaymentId)
            .HasColumnName("provider_payment_id")
            .HasMaxLength(255)
            .IsRequired();

        builder.HasIndex(p => p.ProviderPaymentId)
            .HasDatabaseName("ix_payments_provider_payment_id")
            .IsUnique(); // Provider payment ID must be unique

        // Money value object - owned entity
        builder.OwnsOne(p => p.Amount, money =>
        {
            money.Property(m => m.AmountInCents)
                .HasColumnName("amount_in_cents")
                .IsRequired();

            money.Property(m => m.Currency)
                .HasColumnName("currency")
                .HasMaxLength(3)
                .IsRequired();
        });

        // Status enum
        builder.Property(p => p.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        builder.HasIndex(p => p.Status)
            .HasDatabaseName("ix_payments_status");

        // Timestamps
        builder.Property(p => p.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(p => p.ProcessingAt)
            .HasColumnName("processing_at");

        builder.Property(p => p.PaidAt)
            .HasColumnName("paid_at");

        // Failure information
        builder.Property(p => p.FailureReason)
            .HasColumnName("failure_reason")
            .HasMaxLength(1000);

        builder.Property(p => p.ProviderErrorCode)
            .HasColumnName("provider_error_code")
            .HasMaxLength(100);

        // Provider event ID for idempotency
        builder.Property(p => p.ProviderEventId)
            .HasColumnName("provider_event_id")
            .HasMaxLength(255);

        builder.HasIndex(p => p.ProviderEventId)
            .HasDatabaseName("ix_payments_provider_event_id");

        // Refund information
        builder.Property(p => p.RefundedAt)
            .HasColumnName("refunded_at");

        builder.Property(p => p.RefundReason)
            .HasColumnName("refund_reason")
            .HasMaxLength(500);

        builder.Property(p => p.ProviderRefundId)
            .HasColumnName("provider_refund_id")
            .HasMaxLength(255);

        builder.HasIndex(p => p.ProviderRefundId)
            .HasDatabaseName("ix_payments_provider_refund_id");

        // Metadata as JSON
        builder.Property(p => p.Metadata)
            .HasColumnName("metadata")
            .HasColumnType("jsonb")
            .HasConversion(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => JsonSerializer.Deserialize<Dictionary<string, string>>(v, (JsonSerializerOptions?)null) ?? new Dictionary<string, string>()
            );

        // Ignore domain events - they are not persisted
        builder.Ignore(p => p.DomainEvents);
    }
}
