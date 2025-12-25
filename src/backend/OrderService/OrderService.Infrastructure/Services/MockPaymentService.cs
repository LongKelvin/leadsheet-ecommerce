using Microsoft.Extensions.Logging;
using OrderService.Application.Services;

namespace OrderService.Infrastructure.Services;

/// <summary>
/// Mock payment service for testing purposes
/// Simulates payment processing with configurable success/failure rates
/// </summary>
public sealed class MockPaymentService : IPaymentService
{
    private readonly ILogger<MockPaymentService> _logger;
    private readonly Random _random = new();
    
    // Configuration: Set to 1.0 for always success, 0.0 for always failure
    private const double SUCCESS_RATE = 0.95; // 95% success rate for testing
    private const int PROCESSING_DELAY_MS = 1000; // Simulate processing time

    public MockPaymentService(ILogger<MockPaymentService> logger)
    {
        _logger = logger;
    }

    public async Task<PaymentResult> ProcessPaymentAsync(
        Guid orderId,
        decimal amount,
        string currency,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "🔄 [MOCK PAYMENT] Processing payment for order {OrderId}: {Amount} {Currency}",
            orderId, amount, currency);

        // Simulate processing delay
        await Task.Delay(PROCESSING_DELAY_MS, cancellationToken);

        // Determine success/failure based on configured rate
        var randomValue = _random.NextDouble();
        var isSuccess = randomValue < SUCCESS_RATE;

        if (isSuccess)
        {
            var transactionId = $"MOCK-TXN-{Guid.NewGuid().ToString()[..8].ToUpper()}";
            
            _logger.LogInformation(
                "✅ [MOCK PAYMENT] Payment successful for order {OrderId}. Transaction ID: {TransactionId}",
                orderId, transactionId);

            return PaymentResult.Successful(transactionId);
        }
        else
        {
            var errorMessages = new[]
            {
                "Insufficient funds",
                "Card declined",
                "Invalid card number",
                "Expired card",
                "Payment gateway timeout"
            };
            var errorMessage = errorMessages[_random.Next(errorMessages.Length)];

            _logger.LogWarning(
                "❌ [MOCK PAYMENT] Payment failed for order {OrderId}. Reason: {ErrorMessage}",
                orderId, errorMessage);

            return PaymentResult.Failed($"[MOCK] {errorMessage}");
        }
    }
}

/// <summary>
/// Mock payment service that always succeeds (for demo/testing)
/// </summary>
public sealed class AlwaysSuccessPaymentService : IPaymentService
{
    private readonly ILogger<AlwaysSuccessPaymentService> _logger;

    public AlwaysSuccessPaymentService(ILogger<AlwaysSuccessPaymentService> logger)
    {
        _logger = logger;
    }

    public async Task<PaymentResult> ProcessPaymentAsync(
        Guid orderId,
        decimal amount,
        string currency,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "🔄 [ALWAYS SUCCESS PAYMENT] Processing payment for order {OrderId}: {Amount} {Currency}",
            orderId, amount, currency);

        // Simulate minimal processing delay
        await Task.Delay(500, cancellationToken);

        var transactionId = $"MOCK-SUCCESS-{Guid.NewGuid().ToString()[..8].ToUpper()}";
        
        _logger.LogInformation(
            "✅ [ALWAYS SUCCESS PAYMENT] Payment successful for order {OrderId}. Transaction ID: {TransactionId}",
            orderId, transactionId);

        return PaymentResult.Successful(transactionId);
    }
}

/// <summary>
/// Mock payment service that always fails (for error testing)
/// </summary>
public sealed class AlwaysFailPaymentService : IPaymentService
{
    private readonly ILogger<AlwaysFailPaymentService> _logger;

    public AlwaysFailPaymentService(ILogger<AlwaysFailPaymentService> logger)
    {
        _logger = logger;
    }

    public async Task<PaymentResult> ProcessPaymentAsync(
        Guid orderId,
        decimal amount,
        string currency,
        CancellationToken cancellationToken = default)
    {
        _logger.LogWarning(
            "🔄 [ALWAYS FAIL PAYMENT] Processing payment for order {OrderId}: {Amount} {Currency}",
            orderId, amount, currency);

        // Simulate minimal processing delay
        await Task.Delay(500, cancellationToken);

        _logger.LogWarning(
            "❌ [ALWAYS FAIL PAYMENT] Payment failed for order {OrderId}",
            orderId);

        return PaymentResult.Failed("[MOCK] Payment intentionally failed for testing");
    }
}
