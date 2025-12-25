using FileStorageService.Domain.Interfaces;
using FileStorageService.Infrastructure.Messaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;

namespace FileStorageService.Infrastructure.Configuration.Extensions;

public static class MessagingServiceExtensions
{
    public static IServiceCollection AddMessagingServices(this IServiceCollection services, IConfiguration config)
    {
        // Register RabbitMQ options from configuration - FIXED
        var rabbitMqOptions = CreateRabbitMqOptions(config);

        // Log to verify values are correct
        Console.WriteLine($"[CONFIG CHECK] RabbitMQ Options Loaded:");
        Console.WriteLine($"  HostName: {rabbitMqOptions.HostName}");
        Console.WriteLine($"  Port: {rabbitMqOptions.Port}");
        Console.WriteLine($"  UserName: {rabbitMqOptions.UserName}");
        Console.WriteLine($"  ExchangeName: {rabbitMqOptions.ExchangeName}");

        services.AddSingleton(rabbitMqOptions);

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
        services.AddScoped<IEventPublisher, RabbitMQEventPublisher>();
        services.AddScoped<IEventConsumer, RabbitMQEventConsumer>();

        return services;
    }

    private static RabbitMQOptions CreateRabbitMqOptions(IConfiguration config)
    {
        
        var rabbitSection = config.GetSection("RabbitMq");

        // Read the actual environment variable names
        var hostEnvKey = rabbitSection["Host"];      // e.g., "RABBITMQ_HOST"
        var portEnvKey = rabbitSection["Port"];      // e.g., "RABBITMQ_PORT"
        var userEnvKey = rabbitSection["User"];      // e.g., "RABBITMQ_USER"
        var passEnvKey = rabbitSection["Pass"];      // e.g., "RABBITMQ_PASS"
        var exchangeName = rabbitSection["Exchange"];

        // Now read the VALUES from those environment variable keys
        var hostValue = config[hostEnvKey!];
        var portValue = config[portEnvKey!];
        var userValue = config[userEnvKey!];
        var passValue = config[passEnvKey!];

        // Debug logging
        Console.WriteLine($"[CONFIG DEBUG] Reading configuration:");
        Console.WriteLine($"  Host Key: {hostEnvKey} -> Value: {hostValue ?? "NULL"}");
        Console.WriteLine($"  Port Key: {portEnvKey} -> Value: {portValue ?? "NULL"}");
        Console.WriteLine($"  User Key: {userEnvKey} -> Value: {userValue ?? "NULL"}");
        Console.WriteLine($"  Exchange: {exchangeName ?? "NULL"}");

        return new RabbitMQOptions
        {
            HostName = hostValue ?? "localhost",
            Port = int.TryParse(portValue, out var port) ? port : 5672,
            UserName = userValue ?? "guest",
            Password = passValue ?? "guest",
            ExchangeName = exchangeName ?? "default.exchange"
        };
    }
}