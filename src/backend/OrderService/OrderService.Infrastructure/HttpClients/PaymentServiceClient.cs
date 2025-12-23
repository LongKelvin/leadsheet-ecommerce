using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using OrderService.Application.DTOs;
using OrderService.Application.Services;
using Shared.Infrastructure.Constants;

namespace OrderService.Infrastructure.HttpClients;

/// <summary>
/// HTTP client implementation for Payment Service communication.
/// Handles payment creation and querying via API Gateway.
/// </summary>
public sealed class PaymentServiceClient : IPaymentServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<PaymentServiceClient> _logger;

    /// <summary>
    /// Constructor for typed HttpClient registration.
    /// HttpClient is injected directly by the typed client factory.
    /// </summary>
    public PaymentServiceClient(
        HttpClient httpClient,
        ILogger<PaymentServiceClient> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<PaymentCreationResponse> CreatePaymentAsync(
        Guid orderId,
        Guid userId,
        long amountInCents,
        string currency,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Creating payment for Order {OrderId}, User {UserId}, Amount {AmountInCents} {Currency}",
            orderId, userId, amountInCents, currency);

        var request = new CreatePaymentRequest
        {
            OrderId = orderId,
            UserId = userId,
            Provider = "Stripe",
            AmountInCents = amountInCents,
            Currency = currency,
            Description = $"Payment for Order {orderId}",
            Metadata = new Dictionary<string, string>
            {
                { "order_id", orderId.ToString() },
                { "user_id", userId.ToString() }
            }
        };

        var response = await _httpClient.PostAsJsonAsync("/api/payments", request, cancellationToken);

        // Handle 409 Conflict - payment already exists
        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            _logger.LogWarning("Payment already exists for Order {OrderId}, querying existing payment", orderId);
            var existingPayment = await GetPaymentByOrderAsync(orderId, cancellationToken);
            
            if (existingPayment == null)
            {
                throw new InvalidOperationException($"Payment Service reported conflict but no existing payment found for Order {orderId}");
            }

            return existingPayment;
        }

        // Handle other errors
        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError(
                "Payment Service error {StatusCode}: {ErrorContent}",
                response.StatusCode, errorContent);
            
            throw new HttpRequestException(
                $"Payment Service returned {response.StatusCode}: {errorContent}");
        }

        var paymentResponse = await response.Content.ReadFromJsonAsync<PaymentCreationResponse>(cancellationToken)
            ?? throw new InvalidOperationException("Failed to deserialize payment response");

        _logger.LogInformation(
            "Payment {PaymentId} created successfully for Order {OrderId}",
            paymentResponse.PaymentId, orderId);

        return paymentResponse;
    }

    public async Task<PaymentCreationResponse?> GetPaymentByOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Querying payment for Order {OrderId}", orderId);

        try
        {
            var response = await _httpClient.GetAsync($"/api/payments/order/{orderId}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                _logger.LogWarning("No payment found for Order {OrderId}", orderId);
                return null;
            }

            response.EnsureSuccessStatusCode();

            var paymentResponse = await response.Content.ReadFromJsonAsync<PaymentCreationResponse>(cancellationToken);
            
            _logger.LogInformation(
                "Found existing payment {PaymentId} for Order {OrderId}",
                paymentResponse?.PaymentId, orderId);

            return paymentResponse;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Error querying payment for Order {OrderId}", orderId);
            throw;
        }
    }
}
