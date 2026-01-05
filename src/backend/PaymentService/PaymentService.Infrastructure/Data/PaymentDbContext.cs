using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PaymentService.Domain.Entities;
using PaymentService.Domain.Events;
using PaymentService.Infrastructure.Messaging.Publishers;

namespace PaymentService.Infrastructure.Data;

/// <summary>
/// Database context for Payment Service.
/// Manages payment aggregates and their persistence.
/// Dispatches domain events as integration events after successful commit.
/// </summary>
public sealed class PaymentDbContext : DbContext
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<PaymentDbContext> _logger;

    public PaymentDbContext(
        DbContextOptions<PaymentDbContext> options,
        IServiceProvider serviceProvider,
        ILogger<PaymentDbContext> logger) : base(options)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public DbSet<Payment> Payments { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply all configurations from current assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PaymentDbContext).Assembly);
    }

    /// <summary>
    /// Saves changes and dispatches domain events as integration events.
    /// Events are published AFTER successful database commit to ensure consistency.
    /// </summary>
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // 1. Collect domain events from Payment entities before saving
        var domainEntities = ChangeTracker
            .Entries<Payment>()
            .Where(e => e.Entity.DomainEvents.Any())
            .Select(e => e.Entity)
            .ToList();

        var domainEvents = domainEntities
            .SelectMany(e => e.DomainEvents)
            .ToList();

        if (domainEvents.Any())
        {
            _logger.LogDebug("Collected {Count} domain events to dispatch after commit", domainEvents.Count);
        }

        // 2. Clear events before saving (prevent duplicate dispatch on retry)
        foreach (var entity in domainEntities)
        {
            entity.ClearDomainEvents();
        }

        // 3. Save changes to database FIRST
        var result = await base.SaveChangesAsync(cancellationToken);

        // 4. Dispatch events AFTER successful commit
        if (domainEvents.Any())
        {
            _logger.LogInformation("Database commit successful, dispatching {Count} domain events", domainEvents.Count);
            
            // Use scoped service to get DomainEventPublisher
            using var scope = _serviceProvider.CreateScope();
            var eventPublisher = scope.ServiceProvider.GetRequiredService<IDomainEventPublisher>();

            foreach (var domainEvent in domainEvents)
            {
                try
                {
                    await DispatchDomainEventAsync(domainEvent, eventPublisher, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, 
                        "Failed to dispatch domain event {EventType} with ID {EventId}", 
                        domainEvent.GetType().Name, 
                        domainEvent.EventId);
                    
                    // Re-throw to trigger transaction rollback if within transaction
                    throw;
                }
            }

            _logger.LogInformation("Successfully dispatched all {Count} domain events", domainEvents.Count);
        }

        return result;
    }

    /// <summary>
    /// Dispatches a domain event to the appropriate integration event publisher.
    /// </summary>
    private async Task DispatchDomainEventAsync(
        IDomainEvent domainEvent,
        IDomainEventPublisher publisher,
        CancellationToken cancellationToken)
    {
        switch (domainEvent)
        {
            case PaymentSucceededEvent succeeded:
                _logger.LogInformation(
                    "Publishing PaymentSucceededEvent for payment {PaymentId}, order {OrderId}",
                    succeeded.PaymentId,
                    succeeded.OrderId);
                await publisher.PublishPaymentSucceededAsync(succeeded, cancellationToken);
                break;

            case PaymentFailedEvent failed:
                _logger.LogInformation(
                    "Publishing PaymentFailedEvent for payment {PaymentId}, order {OrderId}",
                    failed.PaymentId,
                    failed.OrderId);
                await publisher.PublishPaymentFailedAsync(failed, cancellationToken);
                break;

            case PaymentRefundedEvent refunded:
                _logger.LogInformation(
                    "PaymentRefundedEvent for payment {PaymentId}, order {OrderId} - not yet migrated to Shared.Messaging",
                    refunded.PaymentId,
                    refunded.OrderId);
                // TODO: Add PaymentRefundedEvent to Shared.Messaging
                break;

            case PaymentCreatedEvent created:
                _logger.LogDebug(
                    "PaymentCreatedEvent for payment {PaymentId} - not publishing as integration event",
                    created.PaymentId);
                // PaymentCreated is domain-only, not published as integration event
                break;

            default:
                _logger.LogWarning(
                    "Unknown domain event type {EventType} - no handler registered",
                    domainEvent.GetType().Name);
                break;
        }
    }

    /// <summary>
    /// Begins an explicit database transaction.
    /// </summary>
    public async Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        return await Database.BeginTransactionAsync(cancellationToken);
    }
}
