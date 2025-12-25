namespace NotificationService.Domain.Enums;

/// <summary>
/// Types of email notifications.
/// </summary>
public enum EmailType
{
    /// <summary>
    /// Order digital delivery with download links.
    /// </summary>
    OrderDigitalDelivery,

    /// <summary>
    /// Order confirmation.
    /// </summary>
    OrderConfirmation,

    /// <summary>
    /// Payment receipt.
    /// </summary>
    PaymentReceipt,

    /// <summary>
    /// Password reset.
    /// </summary>
    PasswordReset,

    /// <summary>
    /// Welcome email.
    /// </summary>
    Welcome
}

/// <summary>
/// Status of email delivery.
/// </summary>
public enum EmailStatus
{
    Pending,
    Sent,
    Failed,
    Bounced
}
