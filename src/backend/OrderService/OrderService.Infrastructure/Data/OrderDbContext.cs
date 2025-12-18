using Microsoft.EntityFrameworkCore;
using OrderService.Infrastructure.EventStore;
using OrderService.Infrastructure.ReadModels;

namespace OrderService.Infrastructure.Data;

/// <summary>
/// DbContext for OrderService event store and read models.
/// Implements event sourcing pattern with two tables:
/// - order_events: Immutable append-only event log
/// - order_read_models: Denormalized projections for queries
/// </summary>
public sealed class OrderDbContext : DbContext
{
    public OrderDbContext(DbContextOptions<OrderDbContext> options) : base(options)
    {
    }

    public DbSet<OrderEventEntity> OrderEvents { get; set; } = null!;
    public DbSet<OrderReadModel> OrderReadModels { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply entity configurations
        modelBuilder.ApplyConfiguration(new OrderEventEntityConfiguration());
        modelBuilder.ApplyConfiguration(new OrderReadModelConfiguration());
    }
}
