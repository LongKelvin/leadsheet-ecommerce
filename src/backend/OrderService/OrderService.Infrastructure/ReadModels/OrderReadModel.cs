using OrderService.Domain.Enums;

namespace OrderService.Infrastructure.ReadModels;

/// <summary>
/// Read model (denormalized projection) for order queries.
/// Maps to order_read_models table.
/// Contains all data needed for queries WITHOUT joins to other services.
/// </summary>
public sealed class OrderReadModel
{
    // Core order data
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }
    public Guid LeadSheetId { get; set; }
    public decimal Price { get; set; }
    public string Currency { get; set; } = "USD";
    public OrderStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? FailureReason { get; set; }

    // Email delivery details (denormalized from UserService and LeadService)
    public string UserEmail { get; set; } = string.Empty;
    public string UserFullName { get; set; } = string.Empty;
    public bool IsAnonymousUser { get; set; }
    public string LeadSheetTitle { get; set; } = string.Empty;
    public string? LeadSheetComposer { get; set; }

    // File delivery details (populated after FileStorageService integration)
    public Guid? DeliveryFileId { get; set; }
    public string? DeliveryFileUrl { get; set; }
    public DateTime? DeliveryFileExpiresAt { get; set; }

    // Email delivery tracking
    public bool EmailSent { get; set; } = false;
    public DateTime? EmailSentAt { get; set; }
    public int EmailDeliveryAttempts { get; set; } = 0;
}
