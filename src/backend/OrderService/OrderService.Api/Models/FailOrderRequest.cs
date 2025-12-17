namespace OrderService.Api.Models;

/// <summary>
/// API request model for marking an order as failed.
/// </summary>
public sealed class FailOrderRequest
{
    /// <summary>
    /// Reason for order failure.
    /// </summary>
    public string FailureReason { get; set; } = string.Empty;
}
