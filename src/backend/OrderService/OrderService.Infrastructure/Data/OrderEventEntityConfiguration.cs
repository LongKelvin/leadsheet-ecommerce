using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using OrderService.Infrastructure.EventStore;

namespace OrderService.Infrastructure.Data;

/// <summary>
/// EF Core configuration for OrderEventEntity (order_events table).
/// </summary>
public sealed class OrderEventEntityConfiguration : IEntityTypeConfiguration<OrderEventEntity>
{
    public void Configure(EntityTypeBuilder<OrderEventEntity> builder)
    {
        builder.ToTable("order_events");

        // Primary key
        builder.HasKey(e => e.EventId);
        builder.Property(e => e.EventId)
            .HasColumnName("event_id")
            .ValueGeneratedOnAdd();

        // Aggregate ID (partition key)
        builder.Property(e => e.AggregateId)
            .HasColumnName("aggregate_id")
            .IsRequired();

        // Event type
        builder.Property(e => e.EventType)
            .HasColumnName("event_type")
            .HasMaxLength(255)
            .IsRequired();

        // Event data (PostgreSQL JSONB)
        builder.Property(e => e.EventData)
            .HasColumnName("event_data")
            .HasColumnType("jsonb")
            .IsRequired();

        // Version (optimistic concurrency)
        builder.Property(e => e.Version)
            .HasColumnName("version")
            .IsRequired();

        // Created timestamp
        builder.Property(e => e.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        // Indexes
        builder.HasIndex(e => e.AggregateId)
            .HasDatabaseName("idx_order_events_aggregate_id");

        builder.HasIndex(e => e.CreatedAt)
            .HasDatabaseName("idx_order_events_created_at")
            .IsDescending();

        builder.HasIndex(e => e.EventType)
            .HasDatabaseName("idx_order_events_event_type");

        // Unique constraint for optimistic concurrency
        builder.HasIndex(e => new { e.AggregateId, e.Version })
            .IsUnique()
            .HasDatabaseName("uq_order_events_aggregate_version");
    }
}
