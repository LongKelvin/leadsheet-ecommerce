using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using PaymentService.Application.Commands.RefundPayment;
using PaymentService.Application.DTOs;
using PaymentService.Application.Interfaces;
using PaymentService.Domain.Entities;
using PaymentService.Domain.Enums;
using PaymentService.Domain.ValueObjects;
using Xunit;

namespace PaymentService.Tests.Integration;

/// <summary>
/// Integration tests for the refund payment flow.
/// Tests RefundPaymentCommandHandler, domain logic, and provider integration.
/// </summary>
public sealed class RefundPaymentTests
{
    private readonly Mock<IPaymentRepository> _repositoryMock;
    private readonly Mock<IPaymentProviderFactory> _providerFactoryMock;
    private readonly Mock<IPaymentProvider> _providerMock;
    private readonly Mock<ILogger<RefundPaymentCommandHandler>> _loggerMock;
    private readonly RefundPaymentCommandHandler _handler;

    public RefundPaymentTests()
    {
        _repositoryMock = new Mock<IPaymentRepository>();
        _providerFactoryMock = new Mock<IPaymentProviderFactory>();
        _providerMock = new Mock<IPaymentProvider>();
        _loggerMock = new Mock<ILogger<RefundPaymentCommandHandler>>();

        _providerFactoryMock
            .Setup(f => f.GetProvider(It.IsAny<PaymentProvider>()))
            .Returns(_providerMock.Object);

        _handler = new RefundPaymentCommandHandler(
            _repositoryMock.Object,
            _providerFactoryMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task RefundPaymentCommand_SuccessfulRefund_ReturnsRefundResponse()
    {
        // Arrange
        var paymentId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        var payment = Payment.Create(
            orderId,
            userId,
            PaymentProvider.Stripe,
            "pi_test123",
            Money.FromCents(10000, "USD"));

        payment.MarkAsProcessing();
        payment.MarkAsSucceeded("evt_test123");

        var command = new RefundPaymentCommand
        {
            PaymentId = paymentId,
            UserId = userId,
            Reason = "Customer requested refund",
            IdempotencyKey = "refund_key_123"
        };

        var refundResult = new PaymentRefundResult
        {
            ProviderRefundId = "re_test123",
            Status = "succeeded",
            AmountInCents = 10000,
            Currency = "USD"
        };

        _repositoryMock
            .Setup(r => r.GetByIdAsync(paymentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(payment);

        _providerMock
            .Setup(p => p.RefundAsync(
                "pi_test123",
                null,
                "Customer requested refund",
                "refund_key_123",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(refundResult);

        _repositoryMock
            .Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var response = await _handler.Handle(command, CancellationToken.None);

        // Assert
        response.Should().NotBeNull();
        response.PaymentId.Should().Be(payment.Id); // Use actual payment ID
        response.ProviderRefundId.Should().Be("re_test123");
        response.Status.Should().Be("Refunded");
        response.AmountInCents.Should().Be(10000);
        response.Currency.Should().Be("USD");
        response.Reason.Should().Be("Customer requested refund");

        payment.Status.Should().Be(PaymentStatus.Refunded);
        payment.ProviderRefundId.Should().Be("re_test123");
        payment.RefundReason.Should().Be("Customer requested refund");
        payment.RefundedAt.Should().NotBeNull();

        _providerMock.Verify(p => p.RefundAsync(
            "pi_test123",
            null,
            "Customer requested refund",
            "refund_key_123",
            It.IsAny<CancellationToken>()), Times.Once);

        _repositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RefundPaymentCommand_PaymentNotFound_ThrowsKeyNotFoundException()
    {
        // Arrange
        var paymentId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var command = new RefundPaymentCommand
        {
            PaymentId = paymentId,
            UserId = userId,
            Reason = "Refund test"
        };

        _repositoryMock
            .Setup(r => r.GetByIdAsync(paymentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Payment?)null);

        // Act
        Func<Task> act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage($"Payment {paymentId} not found.");
    }

    [Fact]
    public async Task RefundPaymentCommand_UnauthorizedUser_ThrowsUnauthorizedAccessException()
    {
        // Arrange
        var paymentId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var differentUserId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        var payment = Payment.Create(
            orderId,
            userId,
            PaymentProvider.Stripe,
            "pi_test456",
            Money.FromCents(5000, "USD"));

        payment.MarkAsProcessing();
        payment.MarkAsSucceeded("evt_test456");

        var command = new RefundPaymentCommand
        {
            PaymentId = paymentId,
            UserId = differentUserId, // Different user
            Reason = "Unauthorized refund attempt"
        };

        _repositoryMock
            .Setup(r => r.GetByIdAsync(paymentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(payment);

        // Act
        Func<Task> act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage($"User {differentUserId} is not authorized to refund this payment.");

        _providerMock.Verify(p => p.RefundAsync(
            It.IsAny<string>(),
            It.IsAny<long?>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RefundPaymentCommand_PaymentNotSucceeded_ThrowsInvalidOperationException()
    {
        // Arrange
        var paymentId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        var payment = Payment.Create(
            orderId,
            userId,
            PaymentProvider.Stripe,
            "pi_test789",
            Money.FromCents(3000, "USD"));

        payment.MarkAsProcessing();
        payment.MarkAsFailed("Card declined", "card_declined", "evt_test789");

        var command = new RefundPaymentCommand
        {
            PaymentId = paymentId,
            UserId = userId,
            Reason = "Refund failed payment"
        };

        _repositoryMock
            .Setup(r => r.GetByIdAsync(paymentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(payment);

        // Act
        Func<Task> act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage($"Cannot refund payment with status {PaymentStatus.Failed}. Only succeeded payments can be refunded.");

        _providerMock.Verify(p => p.RefundAsync(
            It.IsAny<string>(),
            It.IsAny<long?>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RefundPaymentCommand_AlreadyRefunded_ReturnsExistingRefund()
    {
        // Arrange
        var paymentId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        var payment = Payment.Create(
            orderId,
            userId,
            PaymentProvider.Stripe,
            "pi_test_existing",
            Money.FromCents(7500, "USD"));

        payment.MarkAsProcessing();
        payment.MarkAsSucceeded("evt_test_success");
        payment.MarkAsRefunded("re_test_existing", "Already refunded", "evt_test_refund");

        var command = new RefundPaymentCommand
        {
            PaymentId = paymentId,
            UserId = userId,
            Reason = "Duplicate refund attempt",
            IdempotencyKey = "duplicate_key"
        };

        _repositoryMock
            .Setup(r => r.GetByIdAsync(paymentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(payment);

        // Act
        var response = await _handler.Handle(command, CancellationToken.None);

        // Assert
        response.Should().NotBeNull();
        response.PaymentId.Should().Be(payment.Id); // Use actual payment ID
        response.ProviderRefundId.Should().Be("re_test_existing");
        response.Status.Should().Be("Refunded");
        response.AmountInCents.Should().Be(7500);

        // Provider refund should NOT be called (idempotent)
        _providerMock.Verify(p => p.RefundAsync(
            It.IsAny<string>(),
            It.IsAny<long?>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);

        // Database save should NOT be called
        _repositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RefundPaymentCommand_ProviderRefundFails_ThrowsException()
    {
        // Arrange
        var paymentId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        var payment = Payment.Create(
            orderId,
            userId,
            PaymentProvider.Stripe,
            "pi_test_fail",
            Money.FromCents(15000, "USD"));

        payment.MarkAsProcessing();
        payment.MarkAsSucceeded("evt_test_success");

        var command = new RefundPaymentCommand
        {
            PaymentId = paymentId,
            UserId = userId,
            Reason = "Test refund failure"
        };

        _repositoryMock
            .Setup(r => r.GetByIdAsync(paymentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(payment);

        _providerMock
            .Setup(p => p.RefundAsync(
                It.IsAny<string>(),
                It.IsAny<long?>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Stripe refund failed: Insufficient funds"));

        // Act
        Func<Task> act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<Exception>()
            .WithMessage("Stripe refund failed: Insufficient funds");

        // Payment status should remain Succeeded (not refunded)
        payment.Status.Should().Be(PaymentStatus.Succeeded);
        payment.ProviderRefundId.Should().BeNull();

        // Database save should NOT be called on failure
        _repositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
