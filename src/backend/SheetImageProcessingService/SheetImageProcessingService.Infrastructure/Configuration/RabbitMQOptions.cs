using System.ComponentModel.DataAnnotations;

namespace SheetImageProcessingService.Infrastructure.Configuration;

/// <summary>
/// Configuration options for RabbitMQ messaging.
/// </summary>
public class RabbitMQOptions
{
    public const string SectionName = "RabbitMQ";

    /// <summary>
    /// RabbitMQ host name.
    /// </summary>
    [Required]
    public string HostName { get; set; } = "localhost";

    /// <summary>
    /// RabbitMQ port.
    /// </summary>
    [Range(1, 65535)]
    public int Port { get; set; } = 5672;

    /// <summary>
    /// RabbitMQ username.
    /// </summary>
    [Required]
    public string UserName { get; set; } = "guest";

    /// <summary>
    /// RabbitMQ password.
    /// </summary>
    [Required]
    public string Password { get; set; } = "guest";

    /// <summary>
    /// RabbitMQ virtual host.
    /// </summary>
    public string VirtualHost { get; set; } = "/";

    /// <summary>
    /// Exchange name for publishing domain events.
    /// </summary>
    [Required]
    public string ExchangeName { get; set; } = "filestorage.events";

    /// <summary>
    /// Queue name for consuming integration events.
    /// </summary>
    [Required]
    public string QueueName { get; set; } = "sheetprocessing.file.uploaded";

    /// <summary>
    /// Routing key for leadsheet file uploaded events.
    /// Optional - not needed for fanout exchanges.
    /// </summary>
    public string RoutingKey { get; set; } = string.Empty;

    /// <summary>
    /// Maximum retry attempts for failed messages.
    /// </summary>
    [Range(0, 10)]
    public int MaxRetryAttempts { get; set; } = 3;

    /// <summary>
    /// Initial retry delay in milliseconds.
    /// </summary>
    [Range(100, 60000)]
    public int InitialRetryDelayMs { get; set; } = 1000;

    /// <summary>
    /// Validates the configuration options.
    /// </summary>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(HostName))
            throw new InvalidOperationException("RabbitMQ HostName must be specified");

        if (string.IsNullOrWhiteSpace(UserName))
            throw new InvalidOperationException("RabbitMQ UserName must be specified");

        if (string.IsNullOrWhiteSpace(Password))
            throw new InvalidOperationException("RabbitMQ Password must be specified");

        if (string.IsNullOrWhiteSpace(ExchangeName))
            throw new InvalidOperationException("RabbitMQ ExchangeName must be specified");

        if (string.IsNullOrWhiteSpace(QueueName))
            throw new InvalidOperationException("RabbitMQ QueueName must be specified");
    }
}
