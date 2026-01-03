using FileStorageService.Domain.Interfaces;
using FileStorageService.Infrastructure.Messaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace FileStorageService.Infrastructure.Configuration.Extensions;

public static class MessagingServiceExtensions
{
    public static IServiceCollection AddMessagingServices(this IServiceCollection services, IConfiguration config)
    {
        // Register ServiceBusOptions for both paths
        services.AddOptions<ServiceBusOptions>()
            .Bind(config.GetSection(ServiceBusOptions.SectionName));

        // Check if Service Bus is configured (Azure deployment)
        var serviceBusOptions = config.GetSection(ServiceBusOptions.SectionName).Get<ServiceBusOptions>();
        var useServiceBus = !string.IsNullOrEmpty(serviceBusOptions?.ConnectionString);

        if (useServiceBus)
        {
            // Azure Service Bus configuration
            services.AddScoped<IEventPublisher, ServiceBusEventPublisher>();

            // Log that we're using Service Bus
            var serviceProvider = services.BuildServiceProvider();
            var logger = serviceProvider.GetService<ILogger<ServiceBusOptions>>();
            logger?.LogInformation("Using Azure Service Bus for message publishing in FileStorageService");
        }
        else
        {
            // RabbitMQ configuration (local development)
            services.AddSingleton<IConnectionFactory>(sp =>
            {
                var options = sp.GetRequiredService<IOptions<RabbitMQOptions>>().Value;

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
        }

        return services;
    }
}