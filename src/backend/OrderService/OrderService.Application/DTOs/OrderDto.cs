namespace OrderService.Application.DTOs;

/// <summary>
/// Order data transfer object with all denormalized fields for email delivery.
/// </summary>
public sealed class OrderDto
{
    public Guid Id { get; init; }
    public Guid? UserId { get; init; }
    public Guid LeadSheetId { get; init; }
    public decimal Price { get; init; }
    public string Currency { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public DateTime? CompletedAt { get; init; }
    public string? FailureReason { get; init; }
    
    // Email delivery fields
    public string UserEmail { get; init; } = string.Empty;
    public string UserFullName { get; init; } = string.Empty;
    public bool IsAnonymousUser { get; init; }
    public string LeadSheetTitle { get; init; } = string.Empty;
    public string LeadSheetComposer { get; init; } = string.Empty;
    
    // File delivery fields
    public Guid? DeliveryFileId { get; init; }
    public string? DeliveryFileUrl { get; init; }
    public DateTime? DeliveryFileExpiresAt { get; init; }
    
    // Email tracking fields
    public bool EmailSent { get; init; }
    public DateTime? EmailSentAt { get; init; }
    public int EmailDeliveryAttempts { get; init; }
}
