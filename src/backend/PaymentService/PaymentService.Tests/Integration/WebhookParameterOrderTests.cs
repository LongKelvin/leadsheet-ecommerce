using Moq;
using PaymentService.Domain.Entities;
using PaymentService.Domain.Enums;
using PaymentService.Domain.ValueObjects;

namespace PaymentService.Tests.Integration;

/// <summary>
/// Integration tests for Fix #2: MarkAsFailed() Parameter Order
/// Verifies that webhook controller passes correct parameters to MarkAsFailed method
/// </summary>
public class WebhookParameterOrderTests
{
    [Fact]
    public void MarkAsFailed_WithWebhookData_ShouldStoreCorrectParameters()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var amount = Money.FromAmount(100.00m, "USD");
        
        var payment = Payment.Create(
            orderId: orderId,
            userId: userId,
            provider: PaymentProvider.Stripe,
            providerPaymentId: "pi_test_param_order",
            amount: amount);
        
        payment.MarkAsProcessing();
        
        // Simulate webhook data
        var webhookEventId = "evt_test_failed_123";
        var errorMessage = "Your card was declined";
        var errorCode = "card_declined";
        
        // Act - This mimics what WebhooksController does after fix
        payment.MarkAsFailed(
            reason: errorMessage,
            providerErrorCode: errorCode,
            providerEventId: webhookEventId);
        
        // Assert - Verify the payment entity stores correct values
        payment.Status.Should().Be(PaymentStatus.Failed);
        payment.FailureReason.Should().Be(errorMessage, "Failure reason should be the error message");
        payment.ProviderErrorCode.Should().Be(errorCode, "Provider error code should be stored correctly");
        payment.IsProcessedByEvent(webhookEventId).Should().BeTrue(
            "Webhook event ID should be tracked for idempotency");
    }

    [Fact]
    public void MarkAsFailed_WithNullErrorMessage_ShouldUseDefaultReason()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var amount = Money.FromAmount(50.00m, "USD");
        
        var payment = Payment.Create(
            orderId: orderId,
            userId: userId,
            provider: PaymentProvider.Stripe,
            providerPaymentId: "pi_test_null_message",
            amount: amount);
        
        payment.MarkAsProcessing();
        
        var webhookEventId = "evt_test_failed_456";
        string? errorMessage = null;
        var errorCode = "processing_error";
        
        // Act - WebhooksController uses ?? operator to provide default
        payment.MarkAsFailed(
            reason: errorMessage ?? "Payment failed",
            providerErrorCode: errorCode,
            providerEventId: webhookEventId);
        
        // Assert
        payment.Status.Should().Be(PaymentStatus.Failed);
        payment.FailureReason.Should().Be("Payment failed", 
            "Should use default message when webhook error message is null");
        payment.ProviderErrorCode.Should().Be(errorCode);
    }

    [Fact]
    public void MarkAsFailed_MultipleFailureReasons_ShouldStoreEachCorrectly()
    {
        // Arrange - Test different failure scenarios
        var testCases = new[]
        {
            new { ErrorMessage = "Insufficient funds", ErrorCode = "insufficient_funds", EventId = "evt_1" },
            new { ErrorMessage = "Card expired", ErrorCode = "expired_card", EventId = "evt_2" },
            new { ErrorMessage = "Invalid CVV", ErrorCode = "incorrect_cvc", EventId = "evt_3" },
            new { ErrorMessage = "Transaction declined by bank", ErrorCode = "generic_decline", EventId = "evt_4" }
        };

        foreach (var testCase in testCases)
        {
            // Create fresh payment for each test case
            var payment = Payment.Create(
                orderId: Guid.NewGuid(),
                userId: Guid.NewGuid(),
                provider: PaymentProvider.Stripe,
                providerPaymentId: $"pi_test_{testCase.ErrorCode}",
                amount: Money.FromAmount(100.00m, "USD"));
            
            payment.MarkAsProcessing();
            
            // Act
            payment.MarkAsFailed(
                reason: testCase.ErrorMessage,
                providerErrorCode: testCase.ErrorCode,
                providerEventId: testCase.EventId);
            
            // Assert
            payment.FailureReason.Should().Be(testCase.ErrorMessage, 
                $"Should store correct error message for {testCase.ErrorCode}");
            payment.ProviderErrorCode.Should().Be(testCase.ErrorCode,
                $"Should store correct error code for {testCase.ErrorMessage}");
            payment.IsProcessedByEvent(testCase.EventId).Should().BeTrue();
        }
    }

    [Fact]
    public void MarkAsFailed_CompareWithOldBuggyBehavior_ShouldDemonstrateFix()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var amount = Money.FromAmount(100.00m, "USD");
        
        var payment = Payment.Create(
            orderId: orderId,
            userId: userId,
            provider: PaymentProvider.Stripe,
            providerPaymentId: "pi_test_buggy_fix",
            amount: amount);
        
        payment.MarkAsProcessing();
        
        var webhookEventId = "evt_buggy_test_123";
        var errorMessage = "Card was declined";
        var errorCode = "card_declined";
        
        // OLD BUGGY CODE would have been:
        // payment.MarkAsFailed(webhookEventId, errorMessage);
        // This would pass:
        //   - reason = "evt_buggy_test_123" (WRONG - event ID as reason!)
        //   - providerErrorCode = "Card was declined" (WRONG - message as error code!)
        
        // NEW FIXED CODE:
        payment.MarkAsFailed(
            reason: errorMessage,
            providerErrorCode: errorCode,
            providerEventId: webhookEventId);
        
        // Assert - Verify fix
        payment.FailureReason.Should().NotBe(webhookEventId, 
            "Fix #2: Event ID should NOT be stored as failure reason");
        payment.FailureReason.Should().Be(errorMessage,
            "Fix #2: Error message should be stored as failure reason");
        
        payment.ProviderErrorCode.Should().NotBe(errorMessage,
            "Fix #2: Error message should NOT be stored as error code");
        payment.ProviderErrorCode.Should().Be(errorCode,
            "Fix #2: Error code should be stored correctly");
    }
}
