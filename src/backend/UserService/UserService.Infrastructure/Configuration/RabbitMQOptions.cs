namespace UserService.Infrastructure.Configuration;

/// <summary>
/// RabbitMQ connection configuration for MassTransit.
/// Read from appsettings.json RabbitMQ section.
/// Values are environment variable keys following double-indirection pattern.
/// </summary>
public class RabbitMQOptions
{
    public const string SectionName = "RabbitMQ";

    public string HostName { get; set; } = string.Empty;
    public int Port { get; set; } = 5672;
    public string? VirtualHost { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
