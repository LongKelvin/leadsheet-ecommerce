using System.ComponentModel.DataAnnotations;

namespace LeadService.Infrastructure.Messaging;

/// <summary>
/// Configuration options for RabbitMQ connection to SheetImageService processing events.
/// Separate from file storage events to allow independent configuration and scaling.
/// </summary>
public class SheetProcessingRabbitMQOptions
{
    public const string SectionName = "SheetProcessing";

    [Required(ErrorMessage = "SheetProcessing:HostName is required")]
    public string HostName { get; set; } = "localhost";

    [Range(1, 65535, ErrorMessage = "SheetProcessing:Port must be between 1 and 65535")]
    public int Port { get; set; } = 5672;

    [Required(ErrorMessage = "SheetProcessing:UserName is required")]
    public string UserName { get; set; } = "guest";

    [Required(ErrorMessage = "SheetProcessing:Password is required")]
    public string Password { get; set; } = "guest";

    public string VirtualHost { get; set; } = "/";

    [Required(ErrorMessage = "SheetProcessing:ExchangeName is required")]
    public string ExchangeName { get; set; } = "sheetprocessing.events";

    public string QueueName { get; set; } = "leadservice.sheet.preview.generated";
}
