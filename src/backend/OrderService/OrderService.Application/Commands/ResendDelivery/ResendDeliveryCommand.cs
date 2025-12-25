using MediatR;

namespace OrderService.Application.Commands.ResendDelivery;

/// <summary>
/// Command to request resend of download delivery links for an order.
/// </summary>
public sealed class ResendDeliveryCommand : IRequest<ResendDeliveryResult>
{
    public Guid OrderId { get; init; }
    public Guid UserId { get; init; }
}

/// <summary>
/// Result of resend delivery command.
/// </summary>
public sealed class ResendDeliveryResult
{
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public ResendDeliveryErrorType ErrorType { get; init; }

    public static ResendDeliveryResult Succeeded() => new() { Success = true };
    public static ResendDeliveryResult Failed(string message, ResendDeliveryErrorType errorType) => new()
    {
        Success = false,
        ErrorMessage = message,
        ErrorType = errorType
    };
}

public enum ResendDeliveryErrorType
{
    None,
    NotFound,
    Unauthorized,
    InvalidStatus,
    RateLimited
}
