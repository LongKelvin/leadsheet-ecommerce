namespace NotificationService.Application.Models.Email;

/// <summary>
/// Template model for digital delivery email after payment success.
/// </summary>
public sealed class DigitalDeliveryEmailModel : EmailTemplateModel
{
    /// <summary>
    /// Order identifier
    /// </summary>
    public required string OrderId { get; init; }

    /// <summary>
    /// Buyer's name for greeting
    /// </summary>
    public required string BuyerName { get; init; }

    /// <summary>
    /// Number of hours before download links expire
    /// </summary>
    public required int ExpirationHours { get; init; }

    /// <summary>
    /// List of purchased items with download links
    /// </summary>
    public required List<DeliveryItem> Items { get; init; }
}

/// <summary>
/// Represents a single item in the digital delivery
/// </summary>
public sealed class DeliveryItem
{
    /// <summary>
    /// Title of the lead sheet
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// Download URL (secure, time-limited)
    /// </summary>
    public required string DownloadUrl { get; init; }

    /// <summary>
    /// When the download link expires
    /// </summary>
    public required DateTime ExpiresAt { get; init; }
}
