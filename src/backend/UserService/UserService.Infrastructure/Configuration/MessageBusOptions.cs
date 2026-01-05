using System.ComponentModel.DataAnnotations;

namespace UserService.Infrastructure.Configuration;

/// <summary>
/// Message bus configuration supporting both RabbitMQ (local) and Azure Service Bus (production).
/// </summary>
public sealed class MessageBusOptions
{
    public const string SectionName = "MessageBus";

    /// <summary>
    /// Message bus provider: "RabbitMQ" or "AzureServiceBus"
    /// </summary>
    [Required]
    public string Provider { get; init; } = "RabbitMQ";

    /// <summary>
    /// RabbitMQ hostname or connection string key
    /// </summary>
    public string? Host { get; init; }

    /// <summary>
    /// RabbitMQ port
    /// </summary>
    public int Port { get; init; } = 5672;

    /// <summary>
    /// RabbitMQ username or connection string key
    /// </summary>
    public string? Username { get; init; }

    /// <summary>
    /// RabbitMQ password or connection string key
    /// </summary>
    public string? Password { get; init; }

    /// <summary>
    /// RabbitMQ virtual host
    /// </summary>
    public string VirtualHost { get; init; } = "/";

    /// <summary>
    /// Azure Service Bus connection string or connection string key
    /// </summary>
    public string? AzureServiceBusConnectionString { get; init; }
}
