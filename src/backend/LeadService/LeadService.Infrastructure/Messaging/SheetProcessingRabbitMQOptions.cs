namespace LeadService.Infrastructure.Messaging;

/// <summary>
/// Configuration options for RabbitMQ connection to SheetImageService processing events.
/// Separate from file storage events to allow independent configuration and scaling.
/// </summary>
public class SheetProcessingRabbitMQOptions
{
    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";
    public string ExchangeName { get; set; } = "sheetprocessing.events";
    public string QueueName { get; set; } = "leadservice.sheet.preview.generated";
}
