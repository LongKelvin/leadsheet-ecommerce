using System.ComponentModel.DataAnnotations;

namespace SheetImageProcessingService.Infrastructure.Configuration;

/// <summary>
/// Configuration options for RabbitMQ messaging.
/// Secrets are loaded from user-secrets in Development or environment variables in Production.
/// </summary>
public class RabbitMQOptions
{
    public const string SectionName = "RabbitMQ";

    /// <summary>
    /// RabbitMQ host name.
    /// </summary>
    [Required(ErrorMessage = "RabbitMQ:HostName is required")]
    public string HostName { get; init; } = default!;

    /// <summary>
    /// RabbitMQ port.
    /// </summary>
    [Range(1, 65535)]
    public int Port { get; init; } = 5672;

    /// <summary>
    /// RabbitMQ username.
    /// </summary>
    [Required(ErrorMessage = "RabbitMQ:UserName is required")]
    public string UserName { get; init; } = default!;

    /// <summary>
    /// RabbitMQ password.
    /// </summary>
    [Required(ErrorMessage = "RabbitMQ:Password is required")]
    public string Password { get; init; } = default!;

    /// <summary>
    /// RabbitMQ virtual host.
    /// </summary>
    public string VirtualHost { get; init; } = "/";

    /// <summary>
    /// Exchange name for publishing domain events.
    /// </summary>
    [Required(ErrorMessage = "RabbitMQ:ExchangeName is required")]
    public string ExchangeName { get; init; } = "filestorage.events";

    /// <summary>
    /// Queue name for consuming integration events.
    /// </summary>
    [Required(ErrorMessage = "RabbitMQ:QueueName is required")]
    public string QueueName { get; init; } = "sheetprocessing.file.uploaded";

    /// <summary>
    /// Routing key for leadsheet file uploaded events.
    /// Optional - not needed for fanout exchanges.
    /// </summary>
    public string RoutingKey { get; init; } = string.Empty;

    /// <summary>
    /// Maximum retry attempts for failed messages.
    /// </summary>
    [Range(0, 10)]
    public int MaxRetryAttempts { get; init; } = 3;

    /// <summary>
    /// Initial retry delay in milliseconds.
    /// </summary>
    [Range(100, 60000)]
    public int InitialRetryDelayMs { get; init; } = 1000;
}
