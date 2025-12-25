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
/// Integration tests for Fix #1: Domain Event Dispatching
/// Verifies that PaymentDbContext.SaveChangesAsync() automatically collects and dispatches domain events
/// </summary>
public class DomainEventDispatchingTests : IDisposable
{
    private readonly ServiceProvider _serviceProvider;
    private readonly PaymentDbContext _dbContext;
    private readonly Mock<IDomainEventPublisher> _mockEventPublisher;
    private readonly IPaymentRepository _repository;

    public DomainEventDispatchingTests()
    {
        // Setup in-memory database
        var services = new ServiceCollection();
        
        services.AddDbContext<PaymentDbContext>(options =>
            options.UseInMemoryDatabase($"PaymentTest_{Guid.NewGuid()}"));
        
        services.AddLogging();
        
        // Mock DomainEventPublisher to verify events are dispatched
        _mockEventPublisher = new Mock<IDomainEventPublisher>();
        services.AddScoped<IDomainEventPublisher>(_ => _mockEventPublisher.Object);
        
        _serviceProvider = services.BuildServiceProvider();
        _dbContext = _serviceProvider.GetRequiredService<PaymentDbContext>();
        _repository = new Infrastructure.Repositories.PaymentRepository(_dbContext);
    }

    [Fact]
    public async Task SaveChangesAsync_WithPaymentSucceeded_ShouldDispatchPaymentSucceededEvent()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var amount = Money.FromAmount(100.00m, "USD");
        
        var payment = Payment.Create(
            orderId: orderId,
            userId: userId,
            provider: PaymentProvider.Stripe,
            providerPaymentId: "pi_test_success_123",
            amount: amount);
        
        payment.MarkAsProcessing();
        payment.MarkAsSucceeded("evt_test_success_123");
        
        await _repository.AddAsync(payment);
        
        PaymentSucceededEvent? capturedEvent = null;
        _mockEventPublisher
            .Setup(x => x.PublishPaymentSucceededAsync(It.IsAny<PaymentSucceededEvent>(), It.IsAny<CancellationToken>()))
            .Callback<PaymentSucceededEvent, CancellationToken>((evt, _) => capturedEvent = evt)
            .Returns(Task.CompletedTask);
        
        // Act
        await _repository.SaveChangesAsync();
        
        // Assert
        _mockEventPublisher.Verify(
            x => x.PublishPaymentSucceededAsync(It.IsAny<PaymentSucceededEvent>(), It.IsAny<CancellationToken>()),
            Times.Once,
            "PaymentSucceededEvent should be dispatched after SaveChangesAsync");
        
        capturedEvent.Should().NotBeNull();
        capturedEvent!.PaymentId.Should().Be(payment.Id);
        capturedEvent.OrderId.Should().Be(orderId);
        capturedEvent.UserId.Should().Be(userId);
        capturedEvent.Amount.Amount.Should().Be(100.00m);
        capturedEvent.Amount.Currency.Should().Be("USD");
    }

    [Fact]
    public async Task SaveChangesAsync_WithPaymentFailed_ShouldDispatchPaymentFailedEvent()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var amount = Money.FromAmount(50.00m, "USD");
        
        var payment = Payment.Create(
            orderId: orderId,
            userId: userId,
            provider: PaymentProvider.Stripe,
            providerPaymentId: "pi_test_failed_456",
            amount: amount);
        
        payment.MarkAsProcessing();
        payment.MarkAsFailed(
            reason: "Card declined",
            providerErrorCode: "card_declined",
            providerEventId: "evt_test_failed_456");
        
        await _repository.AddAsync(payment);
        
        PaymentFailedEvent? capturedEvent = null;
        _mockEventPublisher
            .Setup(x => x.PublishPaymentFailedAsync(It.IsAny<PaymentFailedEvent>(), It.IsAny<CancellationToken>()))
            .Callback<PaymentFailedEvent, CancellationToken>((evt, _) => capturedEvent = evt)
            .Returns(Task.CompletedTask);
        
        // Act
        await _repository.SaveChangesAsync();
        
        // Assert
        _mockEventPublisher.Verify(
            x => x.PublishPaymentFailedAsync(It.IsAny<PaymentFailedEvent>(), It.IsAny<CancellationToken>()),
            Times.Once,
            "PaymentFailedEvent should be dispatched after SaveChangesAsync");
        
        capturedEvent.Should().NotBeNull();
        capturedEvent!.PaymentId.Should().Be(payment.Id);
        capturedEvent.OrderId.Should().Be(orderId);
        capturedEvent.Reason.Should().Be("Card declined");
    }

    [Fact]
    public async Task SaveChangesAsync_WithPaymentCancelled_ShouldNotDispatchEvent()
    {
        // Arrange - Note: MarkAsCancelled does NOT raise domain events
        var userId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var amount = Money.FromAmount(75.00m, "USD");
        
        var payment = Payment.Create(
            orderId: orderId,
            userId: userId,
            provider: PaymentProvider.Stripe,
            providerPaymentId: "pi_test_cancel",
            amount: amount);
        
        payment.MarkAsCancelled("User cancelled payment");
        
        await _repository.AddAsync(payment);
        
        // Act
        await _repository.SaveChangesAsync();
        
        // Assert - Cancelled payments don't raise domain events
        _mockEventPublisher.Verify(
            x => x.PublishPaymentSucceededAsync(It.IsAny<PaymentSucceededEvent>(), It.IsAny<CancellationToken>()),
            Times.Never,
            "No events should be dispatched for cancelled payments");
        
        _mockEventPublisher.Verify(
            x => x.PublishPaymentFailedAsync(It.IsAny<PaymentFailedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task SaveChangesAsync_MultipleStateChanges_ShouldDispatchCorrectEvent()
    {
        // Arrange - Payment transitions through multiple states
        var userId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var amount = Money.FromAmount(100.00m, "USD");
        
        var payment = Payment.Create(
            orderId: orderId,
            userId: userId,
            provider: PaymentProvider.Stripe,
            providerPaymentId: "pi_test_789",
            amount: amount);
        
        payment.MarkAsProcessing();
        
        await _repository.AddAsync(payment);
        await _repository.SaveChangesAsync(); // Save initial state
        
        _mockEventPublisher.Invocations.Clear();
        
        // Now transition to succeeded
        payment.MarkAsSucceeded("evt_test_success_789");
        await _repository.UpdateAsync(payment);
        
        _mockEventPublisher
            .Setup(x => x.PublishPaymentSucceededAsync(It.IsAny<PaymentSucceededEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        
        // Act
        await _repository.SaveChangesAsync();
        
        // Assert
        _mockEventPublisher.Verify(
            x => x.PublishPaymentSucceededAsync(It.IsAny<PaymentSucceededEvent>(), It.IsAny<CancellationToken>()),
            Times.Once,
            "Should dispatch event from the second SaveChangesAsync");
    }

    [Fact]
    public async Task SaveChangesAsync_NoStateChange_ShouldNotDispatchEvents()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var amount = Money.FromAmount(100.00m, "USD");
        
        var payment = Payment.Create(
            orderId: orderId,
            userId: userId,
            provider: PaymentProvider.Stripe,
            providerPaymentId: "pi_test_no_change",
            amount: amount);
        
        await _repository.AddAsync(payment);
        await _repository.SaveChangesAsync();
        
        _mockEventPublisher.Invocations.Clear();
        
        // Act - Save again without any changes
        await _repository.SaveChangesAsync();
        
        // Assert
        _mockEventPublisher.Verify(
            x => x.PublishPaymentSucceededAsync(It.IsAny<PaymentSucceededEvent>(), It.IsAny<CancellationToken>()),
            Times.Never,
            "No events should be dispatched when no state changes");
        
        _mockEventPublisher.Verify(
            x => x.PublishPaymentFailedAsync(It.IsAny<PaymentFailedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    public void Dispose()
    {
        _dbContext?.Dispose();
        _serviceProvider?.Dispose();
    }
}
