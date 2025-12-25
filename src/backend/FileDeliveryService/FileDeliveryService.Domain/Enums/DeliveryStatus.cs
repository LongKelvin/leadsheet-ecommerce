namespace FileDeliveryService.Domain.Enums;

/// <summary>
/// Status of a file delivery record.
/// </summary>
public enum DeliveryStatus
{
    /// <summary>
    /// Delivery is active and can be used.
    /// </summary>
    Active,

    /// <summary>
    /// Delivery has expired based on ExpiresAt time.
    /// </summary>
    Expired,

    /// <summary>
    /// Delivery has been manually revoked.
    /// </summary>
    Revoked,

    /// <summary>
    /// Delivery has been downloaded at least once.
    /// </summary>
    Downloaded
}
