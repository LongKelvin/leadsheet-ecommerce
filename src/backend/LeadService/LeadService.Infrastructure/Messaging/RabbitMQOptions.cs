using System.ComponentModel.DataAnnotations;

namespace LeadService.Infrastructure.Messaging;

public class RabbitMQOptions
{
    public const string SectionName = "RabbitMq";

    [Required(ErrorMessage = "RabbitMq:HostName is required")]
    public string HostName { get; set; } = "localhost";

    [Range(1, 65535, ErrorMessage = "RabbitMq:Port must be between 1 and 65535")]
    public int Port { get; set; } = 5672;

    [Required(ErrorMessage = "RabbitMq:UserName is required")]
    public string UserName { get; set; } = "guest";

    [Required(ErrorMessage = "RabbitMq:Password is required")]
    public string Password { get; set; } = "guest";

    public string VirtualHost { get; set; } = "/";

    [Required(ErrorMessage = "RabbitMq:ExchangeName is required")]
    public string ExchangeName { get; set; } = "filestorage.events";

    public string QueueName { get; set; } = "leadservice.file.uploaded";
}