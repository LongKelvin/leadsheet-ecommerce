using System.ComponentModel.DataAnnotations;

namespace NotificationService.Infrastructure.Configuration;

/// <summary>
/// Message bus configuration options.
/// Supports RabbitMQ for local development and Azure Service Bus for production.
/// </summary>
public sealed class MessageBusOptions
{
    public const string SectionName = "MessageBus";

    /// <summary>
    /// Message bus provider: "RabbitMQ" or "AzureServiceBus".
    /// </summary>
    [Required(ErrorMessage = "MessageBus Provider is required")]
    public string Provider { get; set; } = "RabbitMQ";

    /// <summary>
    /// RabbitMQ configuration (used when Provider is "RabbitMQ").
    /// </summary>
    public RabbitMQConfig RabbitMQ { get; set; } = new();

    /// <summary>
    /// Azure Service Bus configuration (used when Provider is "AzureServiceBus").
    /// </summary>
    public AzureServiceBusConfig AzureServiceBus { get; set; } = new();
}

/// <summary>
/// RabbitMQ connection settings.
/// </summary>
public sealed class RabbitMQConfig
{
    [Required(ErrorMessage = "RabbitMQ Host is required")]
    public string Host { get; set; } = "localhost";

    [Range(1, 65535, ErrorMessage = "RabbitMQ Port must be between 1 and 65535")]
    public int Port { get; set; } = 5672;

    [Required(ErrorMessage = "RabbitMQ Username is required")]
    public string Username { get; set; } = "guest";

    [Required(ErrorMessage = "RabbitMQ Password is required")]
    public string Password { get; set; } = "guest";

    public string VirtualHost { get; set; } = "/";
}

/// <summary>
/// Azure Service Bus connection settings.
/// </summary>
public sealed class AzureServiceBusConfig
{
    [Required(ErrorMessage = "Azure Service Bus ConnectionString is required when using AzureServiceBus provider")]
    public string ConnectionString { get; set; } = string.Empty;
}
