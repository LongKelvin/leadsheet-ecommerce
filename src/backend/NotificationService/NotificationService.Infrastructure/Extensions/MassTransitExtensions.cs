using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NotificationService.Infrastructure.Configuration;
using NotificationService.Infrastructure.Messaging;

namespace NotificationService.Infrastructure.Extensions;

/// <summary>
/// MassTransit configuration extension for NotificationService.
/// Configures transport based on MessageBus:Provider setting.
/// </summary>
public static class MassTransitExtensions
{
    public static IServiceCollection AddMassTransitMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Configure options
        services.AddOptions<MessageBusOptions>()
            .Bind(configuration.GetSection(MessageBusOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddMassTransit(x =>
        {
            // Register consumers
            x.AddConsumer<FileDeliveryPreparedConsumer>();

            // Get provider from configuration
            var provider = configuration["MessageBus:Provider"];

            if (provider == "RabbitMQ")
            {
                x.UsingRabbitMq((context, cfg) =>
                {
                    var options = context.GetRequiredService<IOptions<MessageBusOptions>>().Value;
                    var rabbitConfig = options.RabbitMQ;

                    cfg.Host(rabbitConfig.Host ?? "localhost", rabbitConfig.VirtualHost ?? "/", h =>
                    {
                        h.Username(rabbitConfig.Username ?? "guest");
                        h.Password(rabbitConfig.Password ?? "guest");
                        
                        if (rabbitConfig.Port != 5672)
                        {
                            // Note: MassTransit RabbitMQ doesn't expose port in fluent API
                            // Port is specified in Host string: "host:port"
                        }
                    });

                    // Retry configuration
                    cfg.UseMessageRetry(r =>
                    {
                        r.Exponential(
                            retryLimit: 5,
                            minInterval: TimeSpan.FromSeconds(1),
                            maxInterval: TimeSpan.FromSeconds(30),
                            intervalDelta: TimeSpan.FromSeconds(5));
                    });

                    // Outbox for reliable messaging
                    cfg.UseInMemoryOutbox(context);

                    // Configure endpoints
                    cfg.ConfigureEndpoints(context);
                });
            }
            else if (provider == "AzureServiceBus")
            {
                x.UsingAzureServiceBus((context, cfg) =>
                {
                    var options = context.GetRequiredService<IOptions<MessageBusOptions>>().Value;
                    cfg.Host(options.AzureServiceBus.ConnectionString);

                    // Retry configuration
                    cfg.UseMessageRetry(r =>
                    {
                        r.Exponential(
                            retryLimit: 5,
                            minInterval: TimeSpan.FromSeconds(1),
                            maxInterval: TimeSpan.FromSeconds(30),
                            intervalDelta: TimeSpan.FromSeconds(5));
                    });

                    // Outbox for reliable messaging
                    cfg.UseInMemoryOutbox(context);

                    // Configure endpoints
                    cfg.ConfigureEndpoints(context);
                });
            }
            else
            {
                throw new InvalidOperationException(
                    $"Unsupported message bus provider: {provider}. Use 'RabbitMQ' or 'AzureServiceBus'.");
            }
        });

        return services;
    }
}
