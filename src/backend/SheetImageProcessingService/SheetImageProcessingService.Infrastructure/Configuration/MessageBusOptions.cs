using System.ComponentModel.DataAnnotations;

namespace SheetImageProcessingService.Infrastructure.Configuration;

/// <summary>
/// Configuration options for MassTransit message bus.
/// Supports both RabbitMQ (local) and Azure Service Bus (production).
/// </summary>
public sealed class MessageBusOptions
{
    public const string SectionName = "MessageBus";

    [Required(ErrorMessage = "MessageBus:Provider is required")]
    public string Provider { get; set; } = "RabbitMQ";

    public RabbitMQConfig RabbitMQ { get; set; } = new();
    public AzureServiceBusConfig AzureServiceBus { get; set; } = new();

    public sealed class RabbitMQConfig
    {
        [Required(ErrorMessage = "MessageBus:RabbitMQ:Host is required")]
        public string Host { get; set; } = string.Empty;

        [Range(1, 65535, ErrorMessage = "MessageBus:RabbitMQ:Port must be between 1 and 65535")]
        public int Port { get; set; } = 5672;

        [Required(ErrorMessage = "MessageBus:RabbitMQ:Username is required")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "MessageBus:RabbitMQ:Password is required")]
        public string Password { get; set; } = string.Empty;

        public string VirtualHost { get; set; } = "/";
    }

    public sealed class AzureServiceBusConfig
    {
        [Required(ErrorMessage = "MessageBus:AzureServiceBus:ConnectionString is required when using Azure Service Bus")]
        public string ConnectionString { get; set; } = string.Empty;
    }
}
