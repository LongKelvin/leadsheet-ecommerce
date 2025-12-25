namespace OrderService.Application.DTOs;

/// <summary>
/// Request model for creating a payment via Payment Service.
/// </summary>
public sealed record CreatePaymentRequest
{
    public required Guid OrderId { get; init; }
    public required Guid UserId { get; init; }
    public required string Provider { get; init; }
    public required long AmountInCents { get; init; }
    public required string Currency { get; init; }
    public string? Description { get; init; }
    public Dictionary<string, string>? Metadata { get; init; }
}

/// <summary>
/// Response model from Payment Service after payment creation.
/// </summary>
public sealed record PaymentCreationResponse
{
    public required Guid PaymentId { get; init; }
    public required Guid OrderId { get; init; }
    public required string Provider { get; init; }
    public required string ProviderPaymentId { get; init; }
    public required string ClientSecret { get; init; }
    public required string Status { get; init; }
    public required long AmountInCents { get; init; }
    public required string Currency { get; init; }
    public required DateTime CreatedAt { get; init; }
}
