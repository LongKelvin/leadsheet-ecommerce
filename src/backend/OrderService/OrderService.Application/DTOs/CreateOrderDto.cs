namespace OrderService.Application.DTOs;

/// <summary>
/// DTO for creating a new order with denormalized data for email delivery.
/// </summary>
public sealed class CreateOrderDto
{
    public Guid LeadSheetId { get; init; }
    public decimal Price { get; init; }
    public string Currency { get; init; } = string.Empty;
    public string UserEmail { get; init; } = string.Empty;
    public string UserFullName { get; init; } = string.Empty;
    public bool IsAnonymousUser { get; init; }
}
