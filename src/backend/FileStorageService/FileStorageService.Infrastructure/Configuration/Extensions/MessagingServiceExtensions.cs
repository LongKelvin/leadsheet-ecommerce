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
        // Register RabbitMQ options from configuration
        var rabbitMqOptions = CreateRabbitMqOptions(config);
        services.AddSingleton(rabbitMqOptions);

        services.AddSingleton<IConnectionFactory>(sp =>
        {
            try
            {
                var options = sp.GetRequiredService<RabbitMQOptions>();

                Console.WriteLine($"RabbitMQ Options: Host={options.HostName}, Port={options.Port}, User={options.UserName}");

                return new ConnectionFactory
                {
                    HostName = options.HostName,
                    Port = options.Port,
                    UserName = options.UserName,
                    Password = options.Password,
                    AutomaticRecoveryEnabled = true,
                    NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
                };
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to create RabbitMQ connection factory", ex);
            }
        });

        //var connectionFactory = CreateConnectionFactory(rabbitMqOptions);
        //services.AddSingleton<IConnectionFactory>(connectionFactory);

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

        var envHostKey = rabbitSection["Host"];
        var envPortKey = rabbitSection["Port"];
        var envUserKey = rabbitSection["User"];
        var envPassKey = rabbitSection["Pass"];
        var exchangeName = rabbitSection["Exchange"];

        return new RabbitMQOptions
        {
            HostName = config[envHostKey!] ?? "localhost",
            Port = int.TryParse(config[envPortKey!], out var port) ? port : 5672,
            UserName = config[envUserKey!] ?? "guest",
            Password = config[envPassKey!] ?? "guest",
            ExchangeName = exchangeName ?? "default.exchange"
        };
    }

    private static ConnectionFactory CreateConnectionFactory(RabbitMQOptions options)
    {
        return new ConnectionFactory
        {
            HostName = options.HostName,
            Port = options.Port,
            UserName = options.UserName,
            Password = options.Password,
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
        };
    }
}