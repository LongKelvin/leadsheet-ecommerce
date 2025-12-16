using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;
using SheetImageProcessingService.Application.Interfaces;

namespace SheetImageProcessingService.Infrastructure.Configuration;

/// <summary>
/// Extension methods for registering messaging services.
/// Follows the pattern from FileStorageService.Infrastructure.Configuration.Extensions.
/// </summary>
public static class MessagingServiceExtensions
{
    public static IServiceCollection AddMessagingServices(this IServiceCollection services, IConfiguration config)
    {
        // Register RabbitMQ options from configuration using double-indirection pattern
        var rabbitMqOptions = CreateRabbitMqOptions(config);

        // Log to verify values are correct
        Console.WriteLine($"[CONFIG CHECK] RabbitMQ Options Loaded:");
        Console.WriteLine($"  HostName: {rabbitMqOptions.HostName}");
        Console.WriteLine($"  Port: {rabbitMqOptions.Port}");
        Console.WriteLine($"  UserName: {rabbitMqOptions.UserName}");
        Console.WriteLine($"  ExchangeName: {rabbitMqOptions.ExchangeName}");
        Console.WriteLine($"  QueueName: {rabbitMqOptions.QueueName}");

        services.AddSingleton(rabbitMqOptions);

        // Register RabbitMQ connection factory
        services.AddSingleton<IConnectionFactory>(sp =>
        {
            var options = sp.GetRequiredService<RabbitMQOptions>();
            Console.WriteLine($"[CONNECTION FACTORY] Creating with Host={options.HostName}, Port={options.Port}, User={options.UserName}");

            return new ConnectionFactory
            {
                HostName = options.HostName,
                Port = options.Port,
                UserName = options.UserName,
                Password = options.Password,
                VirtualHost = options.VirtualHost,
                AutomaticRecoveryEnabled = true,
                NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
            };
        });

        // Register RabbitMQ connection as singleton
        services.AddSingleton<IConnection>(sp =>
        {
            var factory = sp.GetRequiredService<IConnectionFactory>();
            return factory.CreateConnectionAsync().GetAwaiter().GetResult();
        });

        // Register RabbitMQ channel factory
        services.AddTransient<IChannel>(sp =>
        {
            var connection = sp.GetRequiredService<IConnection>();
            return connection.CreateChannelAsync().GetAwaiter().GetResult();
        });

        // Register messaging services
        services.AddScoped<IEventPublisher, Messaging.RabbitMQEventPublisher>();

        // Register background consumer service
        services.AddHostedService<Messaging.RabbitMQConsumerService>();

        return services;
    }

    private static RabbitMQOptions CreateRabbitMqOptions(IConfiguration config)
    {
        var rabbitSection = config.GetSection("RabbitMq");

        // Read the actual environment variable names (double-indirection pattern)
        var hostEnvKey = rabbitSection["Host"];      // e.g., "RABBITMQ_HOST"
        var portEnvKey = rabbitSection["Port"];      // e.g., "RABBITMQ_PORT"
        var userEnvKey = rabbitSection["User"];      // e.g., "RABBITMQ_USER"
        var passEnvKey = rabbitSection["Pass"];      // e.g., "RABBITMQ_PASS"
        var vhostEnvKey = rabbitSection["VirtualHost"]; // e.g., "RABBITMQ_VIRTUALHOST"
        var exchangeName = rabbitSection["Exchange"];
        var queueName = rabbitSection["Queue"];

        // Now read the VALUES from those environment variable keys
        var hostValue = config[hostEnvKey!];
        var portValue = config[portEnvKey!];
        var userValue = config[userEnvKey!];
        var passValue = config[passEnvKey!];
        var vhostValue = config[vhostEnvKey!];

        // Debug logging
        Console.WriteLine($"[CONFIG DEBUG] Reading configuration:");
        Console.WriteLine($"  Host Key: {hostEnvKey} -> Value: {hostValue ?? "NULL"}");
        Console.WriteLine($"  Port Key: {portEnvKey} -> Value: {portValue ?? "NULL"}");
        Console.WriteLine($"  User Key: {userEnvKey} -> Value: {userValue ?? "NULL"}");
        Console.WriteLine($"  VHost Key: {vhostEnvKey} -> Value: {vhostValue ?? "NULL"}");
        Console.WriteLine($"  Exchange: {exchangeName ?? "NULL"}");
        Console.WriteLine($"  Queue: {queueName ?? "NULL"}");

        return new RabbitMQOptions
        {
            HostName = hostValue ?? "localhost",
            Port = int.TryParse(portValue, out var port) ? port : 5672,
            UserName = userValue ?? "guest",
            Password = passValue ?? "guest",
            VirtualHost = vhostValue ?? "/",
            ExchangeName = exchangeName ?? "filestorage.events",
            QueueName = queueName ?? "sheetprocessing.file.uploaded"
        };
    }
}
