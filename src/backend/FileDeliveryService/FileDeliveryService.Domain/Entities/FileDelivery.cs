using FileDeliveryService.Domain.Enums;

namespace FileDeliveryService.Domain.Entities;

/// <summary>
/// Represents a secure file delivery record for a purchased lead sheet.
/// </summary>
public sealed class FileDelivery
{
    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid LeadSheetId { get; private set; }
    public Guid UserId { get; private set; }
    public string BuyerEmail { get; private set; } = string.Empty;
    public string Token { get; private set; } = string.Empty;
    public DateTime ExpiresAt { get; private set; }
    public DeliveryStatus Status { get; private set; }
    public DateTime? DownloadedAt { get; private set; }
    public int DownloadCount { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public string? RevokedReason { get; private set; }

    // Denormalized for convenience
    public string LeadSheetTitle { get; private set; } = string.Empty;
    public string? StorageObjectKey { get; private set; }

    private FileDelivery() { }

    /// <summary>
    /// Creates a new file delivery record with a secure token.
    /// </summary>
    public static FileDelivery Create(
        Guid orderId,
        Guid leadSheetId,
        Guid userId,
        string buyerEmail,
        string leadSheetTitle,
        string? storageObjectKey,
        TimeSpan tokenValidity)
    {
        return new FileDelivery
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            LeadSheetId = leadSheetId,
            UserId = userId,
            BuyerEmail = buyerEmail,
            LeadSheetTitle = leadSheetTitle,
            StorageObjectKey = storageObjectKey,
            Token = GenerateSecureToken(),
            ExpiresAt = DateTime.UtcNow.Add(tokenValidity),
            Status = DeliveryStatus.Active,
            DownloadCount = 0,
            CreatedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Validates if the delivery is currently accessible.
    /// </summary>
    public bool IsAccessible()
    {
        if (Status == DeliveryStatus.Revoked)
            return false;

        if (DateTime.UtcNow > ExpiresAt)
        {
            Status = DeliveryStatus.Expired;
            return false;
        }

        return Status == DeliveryStatus.Active || Status == DeliveryStatus.Downloaded;
    }

    /// <summary>
    /// Records a download attempt.
    /// </summary>
    public void RecordDownload()
    {
        DownloadCount++;
        DownloadedAt = DateTime.UtcNow;

        if (Status == DeliveryStatus.Active)
        {
            Status = DeliveryStatus.Downloaded;
        }
    }

    /// <summary>
    /// Revokes the delivery.
    /// </summary>
    public void Revoke(string? reason = null)
    {
        Status = DeliveryStatus.Revoked;
        RevokedAt = DateTime.UtcNow;
        RevokedReason = reason;
    }

    /// <summary>
    /// Regenerates the token for resend functionality.
    /// </summary>
    public void RegenerateToken(TimeSpan tokenValidity)
    {
        Token = GenerateSecureToken();
        ExpiresAt = DateTime.UtcNow.Add(tokenValidity);
        Status = DeliveryStatus.Active;
    }

    /// <summary>
    /// Updates the storage object key.
    /// </summary>
    public void UpdateStorageObjectKey(string objectKey)
    {
        StorageObjectKey = objectKey;
    }

    private static string GenerateSecureToken()
    {
        var bytes = new byte[32];
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        rng.GetBytes(bytes);
        return Convert.ToBase64String(bytes).Replace("+", "-").Replace("/", "_").TrimEnd('=');
    }
}
