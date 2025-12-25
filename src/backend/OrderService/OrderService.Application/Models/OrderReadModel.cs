namespace OrderService.Application.Models;

/// <summary>
/// Read model for order queries (Application layer abstraction).
/// </summary>
public sealed class OrderReadModel
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; } // Now non-nullable - guest users created for anonymous purchases
    public Guid LeadSheetId { get; set; }
    public decimal Price { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? FailureReason { get; set; }
    
    // Email delivery fields
    public string UserEmail { get; set; } = string.Empty;
    public string UserFullName { get; set; } = string.Empty;
    public bool IsAnonymousUser { get; set; }
    public string LeadSheetTitle { get; set; } = string.Empty;
    public string LeadSheetComposer { get; set; } = string.Empty;
    
    // File delivery fields
    public Guid? DeliveryFileId { get; set; }
    public string? DeliveryFileUrl { get; set; }
    public DateTime? DeliveryFileExpiresAt { get; set; }
    
    // Email tracking fields
    public bool EmailSent { get; set; }
    public DateTime? EmailSentAt { get; set; }
    public int EmailDeliveryAttempts { get; set; }
}
