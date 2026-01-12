using System.ComponentModel.DataAnnotations;

namespace UserService.Infrastructure.Configuration;

/// <summary>
/// Configuration for messaging transport selection and behavior.
/// </summary>
public class MessagingOptions
{
    public const string SectionName = "Messaging";

    /// <summary>
    /// Transport to use: "RabbitMQ" or "AzureServiceBus"
    /// </summary>
    [Required(ErrorMessage = "Messaging:Transport is required")]
    public string Transport { get; set; } = "RabbitMQ";

    /// <summary>
    /// Enable outbox pattern for transactional messaging.
    /// Recommended for production to ensure at-least-once delivery.
    /// </summary>
    public bool EnableOutbox { get; set; } = false;

    /// <summary>
    /// Number of immediate retries before exponential backoff.
    /// </summary>
    public int ImmediateRetryCount { get; set; } = 3;

    /// <summary>
    /// Number of incremental retries with exponential backoff.
    /// </summary>
    public int IncrementalRetryCount { get; set; } = 5;

    /// <summary>
    /// Initial retry interval in seconds.
    /// </summary>
    public int InitialRetryIntervalSeconds { get; set; } = 2;

    /// <summary>
    /// Retry interval increment in seconds.
    /// </summary>
    public int RetryIntervalIncrementSeconds { get; set; } = 2;
}
