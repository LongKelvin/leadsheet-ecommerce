using System.ComponentModel.DataAnnotations;

namespace UserService.Infrastructure.Messaging;

public class RabbitMQOptions
{
    public const string SectionName = "RabbitMq";

    [Required(ErrorMessage = "RabbitMq:Host is required")]
    public string HostName { get; set; } = "localhost";

    [Range(1, 65535)]
    public int Port { get; set; } = 5672;

    [Required(ErrorMessage = "RabbitMq:User is required")]
    public string UserName { get; set; } = "guest";

    [Required(ErrorMessage = "RabbitMq:Pass is required")]
    public string Password { get; set; } = "guest";

    public string VirtualHost { get; set; } = "/";

    [Required(ErrorMessage = "RabbitMq:Exchange is required")]
    public string ExchangeName { get; set; } = "filestorage.events";

    public string QueueName { get; set; } = "userservice.file.uploaded";
}
