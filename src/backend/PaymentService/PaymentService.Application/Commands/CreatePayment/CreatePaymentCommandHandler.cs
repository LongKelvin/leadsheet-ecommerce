using MediatR;
using Microsoft.Extensions.Logging;
using PaymentService.Application.DTOs;
using PaymentService.Application.Interfaces;
using PaymentService.Domain.Entities;
using PaymentService.Domain.ValueObjects;

namespace PaymentService.Application.Commands.CreatePayment;

/// <summary>
/// Handler for CreatePaymentCommand.
/// Orchestrates payment creation with provider and persistence.
/// </summary>
public sealed class CreatePaymentCommandHandler : IRequestHandler<CreatePaymentCommand, CreatePaymentResponse>
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly IPaymentProviderFactory _providerFactory;
    private readonly ILogger<CreatePaymentCommandHandler> _logger;

    public CreatePaymentCommandHandler(
        IPaymentRepository paymentRepository,
        IPaymentProviderFactory providerFactory,
        ILogger<CreatePaymentCommandHandler> logger)
    {
        _paymentRepository = paymentRepository;
        _providerFactory = providerFactory;
        _logger = logger;
    }

    public async Task<CreatePaymentResponse> Handle(CreatePaymentCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Creating payment for order {OrderId}, user {UserId}, amount {Amount} {Currency}, provider {Provider}",
            request.OrderId, request.UserId, request.AmountInCents / 100m, request.Currency, request.Provider);

        // Check if payment already exists for this order
        var existingPayment = await _paymentRepository.GetByOrderIdAsync(request.OrderId, cancellationToken);
        if (existingPayment is not null)
        {
            _logger.LogWarning("Payment already exists for order {OrderId}: {PaymentId}", request.OrderId, existingPayment.Id);
            throw new InvalidOperationException($"Payment already exists for order {request.OrderId}.");
        }

        // Get payment provider
        var provider = _providerFactory.GetProvider(request.Provider);

        // Create payment with provider (e.g., Stripe PaymentIntent)
        var providerResult = await provider.CreatePaymentAsync(
            request.OrderId,
            request.UserId,
            request.AmountInCents,
            request.Currency,
            request.Metadata,
            cancellationToken);

        _logger.LogInformation(
            "Provider payment created: {ProviderPaymentId}, status: {Status}",
            providerResult.ProviderPaymentId, providerResult.Status);

        // Create domain entity
        var money = Money.FromCents(request.AmountInCents, request.Currency);
        var payment = Payment.Create(
            request.OrderId,
            request.UserId,
            request.Provider,
            providerResult.ProviderPaymentId,
            money);

        // Add provider metadata
        if (providerResult.Metadata is not null)
        {
            foreach (var kvp in providerResult.Metadata)
            {
                payment.AddMetadata(kvp.Key, kvp.Value);
            }
        }

        // Persist payment
        await _paymentRepository.AddAsync(payment, cancellationToken);
        await _paymentRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Payment created successfully: {PaymentId}", payment.Id);

        // Return response with provider details for frontend
        return new CreatePaymentResponse
        {
            PaymentId = payment.Id,
            OrderId = payment.OrderId,
            Provider = payment.Provider.ToString(),
            ProviderPaymentId = payment.ProviderPaymentId,
            ClientSecret = providerResult.ClientSecret,
            Status = payment.Status.ToString(),
            AmountInCents = payment.Amount.AmountInCents,
            Currency = payment.Amount.Currency,
            CreatedAt = payment.CreatedAt
        };
    }
}
