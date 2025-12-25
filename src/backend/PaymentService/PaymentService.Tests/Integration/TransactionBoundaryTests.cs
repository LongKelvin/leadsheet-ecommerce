using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using PaymentService.Application.Interfaces;
using PaymentService.Domain.Entities;
using PaymentService.Domain.Enums;
using PaymentService.Domain.Events;
using PaymentService.Domain.ValueObjects;
using PaymentService.Infrastructure.Data;
using PaymentService.Infrastructure.Messaging.Publishers;

namespace PaymentService.Tests.Integration;

/// <summary>
/// Integration tests for Fix #3: Transaction Boundary for Atomic Event Publishing
/// Verifies that transaction rollback works correctly when event publishing fails
/// </summary>
public class TransactionBoundaryTests : IDisposable
{
    private readonly ServiceProvider _serviceProvider;
    private readonly PaymentDbContext _dbContext;
    private readonly Mock<IDomainEventPublisher> _mockEventPublisher;
    private readonly IPaymentRepository _repository;

    public TransactionBoundaryTests()
    {
        var services = new ServiceCollection();
        
        services.AddDbContext<PaymentDbContext>(options =>
        {
            options.UseInMemoryDatabase($"PaymentTest_{Guid.NewGuid()}");
            // Suppress transaction warnings for in-memory database
            options.ConfigureWarnings(warnings => 
                warnings.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.AmbientTransactionWarning));
        });
        
        services.AddLogging();
        
        _mockEventPublisher = new Mock<IDomainEventPublisher>();
        services.AddScoped<IDomainEventPublisher>(_ => _mockEventPublisher.Object);
        
        _serviceProvider = services.BuildServiceProvider();
        _dbContext = _serviceProvider.GetRequiredService<PaymentDbContext>();
        _repository = new Infrastructure.Repositories.PaymentRepository(_dbContext);
    }

    [Fact]
    public async Task Transaction_EventPublishingFails_ShouldRollbackDatabaseChanges()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var amount = Money.FromAmount(100.00m, "USD");
        
        var payment = Payment.Create(
            orderId: orderId,
            userId: userId,
            provider: PaymentProvider.Stripe,
            providerPaymentId: "pi_test_rollback",
            amount: amount);
        
        await _repository.AddAsync(payment);
        await _repository.SaveChangesAsync(); // Save initial state
        
        // Setup mock to throw exception during event publishing (simulating RabbitMQ failure)
        _mockEventPublisher
            .Setup(x => x.PublishPaymentSucceededAsync(It.IsAny<PaymentSucceededEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("RabbitMQ connection failed"));
        
        // Act & Assert
        await using var transaction = await _repository.BeginTransactionAsync();
        
        try
        {
            payment.MarkAsProcessing();
            payment.MarkAsSucceeded("evt_test_rollback_123");
            
            await _repository.UpdateAsync(payment);
            await _repository.SaveChangesAsync(); // This should throw due to event publishing failure
            
            await transaction.CommitAsync();
            
            Assert.Fail("Should have thrown exception during event publishing");
        }
        catch (InvalidOperationException ex) when (ex.Message == "RabbitMQ connection failed")
        {
            // Expected exception - now rollback
            await transaction.RollbackAsync();
            
            // Verify database changes were rolled back
            var paymentFromDb = await _repository.GetByIdAsync(payment.Id);
            paymentFromDb.Should().NotBeNull();
            paymentFromDb!.Status.Should().Be(PaymentStatus.Created, 
                "Fix #3: Transaction rollback should revert status change");
            
            paymentFromDb.ProviderEventId.Should().BeNull(
                "Fix #3: Event ID should not be stored after rollback");
        }
    }

    [Fact]
    public async Task Transaction_Commit_ShouldPersistChangesAndPublishEvents()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var amount = Money.FromAmount(100.00m, "USD");
        
        var payment = Payment.Create(
            orderId: orderId,
            userId: userId,
            provider: PaymentProvider.Stripe,
            providerPaymentId: "pi_test_commit",
            amount: amount);
        
        await _repository.AddAsync(payment);
        await _repository.SaveChangesAsync();
        
        _mockEventPublisher
            .Setup(x => x.PublishPaymentSucceededAsync(It.IsAny<PaymentSucceededEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        
        // Act
        await using var transaction = await _repository.BeginTransactionAsync();
        
        payment.MarkAsProcessing();
        payment.MarkAsSucceeded("evt_test_commit_456");
        
        await _repository.UpdateAsync(payment);
        await _repository.SaveChangesAsync();
        await transaction.CommitAsync();
        
        // Assert
        var paymentFromDb = await _repository.GetByIdAsync(payment.Id);
        paymentFromDb.Should().NotBeNull();
        paymentFromDb!.Status.Should().Be(PaymentStatus.Succeeded,
            "Fix #3: Transaction commit should persist status change");
        
        paymentFromDb.ProviderEventId.Should().Be("evt_test_commit_456",
            "Fix #3: Event ID should be persisted after commit");
        
        _mockEventPublisher.Verify(
            x => x.PublishPaymentSucceededAsync(It.IsAny<PaymentSucceededEvent>(), It.IsAny<CancellationToken>()),
            Times.Once,
            "Fix #3: Event should be published before commit");
    }

    [Fact]
    public async Task Transaction_MultipleOperations_AtomicCommit()
    {
        // Arrange - Create multiple payments in same transaction
        var userId = Guid.NewGuid();
        var payment1 = Payment.Create(
            orderId: Guid.NewGuid(),
            userId: userId,
            provider: PaymentProvider.Stripe,
            providerPaymentId: "pi_test_multi_1",
            amount: Money.FromAmount(50.00m, "USD"));
        
        var payment2 = Payment.Create(
            orderId: Guid.NewGuid(),
            userId: userId,
            provider: PaymentProvider.Stripe,
            providerPaymentId: "pi_test_multi_2",
            amount: Money.FromAmount(75.00m, "USD"));
        
        _mockEventPublisher
            .Setup(x => x.PublishPaymentSucceededAsync(It.IsAny<PaymentSucceededEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        
        // Act
        await using var transaction = await _repository.BeginTransactionAsync();
        
        await _repository.AddAsync(payment1);
        await _repository.AddAsync(payment2);
        
        payment1.MarkAsProcessing();
        payment1.MarkAsSucceeded("evt_1");
        
        payment2.MarkAsProcessing();
        payment2.MarkAsSucceeded("evt_2");
        
        await _repository.UpdateAsync(payment1);
        await _repository.UpdateAsync(payment2);
        await _repository.SaveChangesAsync();
        await transaction.CommitAsync();
        
        // Assert
        var payments = await _dbContext.Payments.ToListAsync();
        payments.Should().HaveCount(2, "Both payments should be persisted");
        payments.All(p => p.Status == PaymentStatus.Succeeded).Should().BeTrue(
            "Fix #3: All operations in transaction should commit atomically");
        
        _mockEventPublisher.Verify(
            x => x.PublishPaymentSucceededAsync(It.IsAny<PaymentSucceededEvent>(), It.IsAny<CancellationToken>()),
            Times.Exactly(2),
            "Fix #3: Events for all payments should be published");
    }

    [Fact]
    public async Task Transaction_RollbackWithoutCommit_ShouldDiscardChanges()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var amount = Money.FromAmount(100.00m, "USD");
        
        var payment = Payment.Create(
            orderId: orderId,
            userId: userId,
            provider: PaymentProvider.Stripe,
            providerPaymentId: "pi_test_manual_rollback",
            amount: amount);
        
        await _repository.AddAsync(payment);
        await _repository.SaveChangesAsync();
        
        var originalStatus = payment.Status;
        
        // Act
        await using var transaction = await _repository.BeginTransactionAsync();
        
        payment.MarkAsProcessing();
        payment.MarkAsSucceeded("evt_test_manual_rollback");
        
        await _repository.UpdateAsync(payment);
        await _repository.SaveChangesAsync();
        
        // Explicitly rollback instead of commit
        await transaction.RollbackAsync();
        
        // Assert
        var paymentFromDb = await _repository.GetByIdAsync(payment.Id);
        paymentFromDb.Should().NotBeNull();
        paymentFromDb!.Status.Should().Be(originalStatus,
            "Fix #3: Manual rollback should revert all changes");
    }

    [Fact]
    public async Task Transaction_WithoutExplicitTransaction_ShouldStillDispatchEvents()
    {
        // Arrange - Test that normal SaveChangesAsync still works without explicit transaction
        var userId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var amount = Money.FromAmount(100.00m, "USD");
        
        var payment = Payment.Create(
            orderId: orderId,
            userId: userId,
            provider: PaymentProvider.Stripe,
            providerPaymentId: "pi_test_no_transaction",
            amount: amount);
        
        payment.MarkAsProcessing();
        payment.MarkAsSucceeded("evt_no_explicit_transaction");
        
        await _repository.AddAsync(payment);
        
        _mockEventPublisher
            .Setup(x => x.PublishPaymentSucceededAsync(It.IsAny<PaymentSucceededEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        
        // Act - No explicit transaction, just SaveChangesAsync
        await _repository.SaveChangesAsync();
        
        // Assert
        _mockEventPublisher.Verify(
            x => x.PublishPaymentSucceededAsync(It.IsAny<PaymentSucceededEvent>(), It.IsAny<CancellationToken>()),
            Times.Once,
            "Events should be dispatched even without explicit transaction");
        
        var paymentFromDb = await _repository.GetByIdAsync(payment.Id);
        paymentFromDb.Should().NotBeNull();
        paymentFromDb!.Status.Should().Be(PaymentStatus.Succeeded);
    }

    public void Dispose()
    {
        _dbContext?.Dispose();
        _serviceProvider?.Dispose();
    }
}
