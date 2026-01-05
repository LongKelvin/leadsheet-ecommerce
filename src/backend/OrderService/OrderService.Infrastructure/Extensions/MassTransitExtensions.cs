using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OrderService.Infrastructure.Configuration;
using OrderService.Infrastructure.Messaging.Consumers;

namespace OrderService.Infrastructure.Extensions;

/// <summary>
/// MassTransit configuration extension for OrderService.
/// Configures transport based on MessageBus:Provider setting.
/// </summary>
public static class MassTransitExtensions
{
    public static IServiceCollection AddMassTransitMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<MessageBusOptions>()
            .Bind(configuration.GetSection(MessageBusOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddMassTransit(x =>
        {
            // Register consumers
            x.AddConsumer<PaymentSucceededEventConsumer>();
            x.AddConsumer<PaymentFailedEventConsumer>();
            x.AddConsumer<PaymentRefundedEventConsumer>();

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
                    });

                    cfg.UseMessageRetry(r =>
                    {
                        r.Exponential(
                            retryLimit: 5,
                            minInterval: TimeSpan.FromSeconds(1),
                            maxInterval: TimeSpan.FromSeconds(30),
                            intervalDelta: TimeSpan.FromSeconds(5));
                    });

                    cfg.UseInMemoryOutbox(context);
                    cfg.ConfigureEndpoints(context);
                });
            }
            else if (provider == "AzureServiceBus")
            {
                x.UsingAzureServiceBus((context, cfg) =>
                {
                    var options = context.GetRequiredService<IOptions<MessageBusOptions>>().Value;
                    cfg.Host(options.AzureServiceBus.ConnectionString);

                    cfg.UseMessageRetry(r =>
                    {
                        r.Exponential(
                            retryLimit: 5,
                            minInterval: TimeSpan.FromSeconds(1),
                            maxInterval: TimeSpan.FromSeconds(30),
                            intervalDelta: TimeSpan.FromSeconds(5));
                    });

                    cfg.UseInMemoryOutbox(context);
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
