using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SheetImageProcessingService.Infrastructure.Configuration;
using SheetImageProcessingService.Infrastructure.Messaging;

namespace SheetImageProcessingService.Infrastructure.Extensions;

public static class MassTransitExtensions
{
    public static IServiceCollection AddMassTransitMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddMassTransit(x =>
        {
            // Register consumer
            x.AddConsumer<FileUploadedEventConsumer>();

            x.UsingRabbitMq((context, cfg) =>
            {
                var options = context.GetRequiredService<IOptions<MessageBusOptions>>().Value;
                var provider = configuration["MessageBus:Provider"] ?? options.Provider;

                if (provider.Equals("AzureServiceBus", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("Azure Service Bus configuration attempted in RabbitMQ setup");
                }

                var hostValue = configuration[options.RabbitMQ.Host];
                var portValue = configuration[options.RabbitMQ.Port.ToString()];
                var usernameValue = configuration[options.RabbitMQ.Username];
                var passwordValue = configuration[options.RabbitMQ.Password];
                var virtualHostValue = configuration[options.RabbitMQ.VirtualHost];

                cfg.Host(hostValue, virtualHostValue, h =>
                {
                    h.Username(usernameValue);
                    h.Password(passwordValue);
                });

                cfg.ConfigureEndpoints(context);

                cfg.UseMessageRetry(r => r.Exponential(
                    retryLimit: 5,
                    minInterval: TimeSpan.FromSeconds(1),
                    maxInterval: TimeSpan.FromSeconds(30),
                    intervalDelta: TimeSpan.FromSeconds(5)
                ));

                cfg.UseInMemoryOutbox();
            });

            x.UsingAzureServiceBus((context, cfg) =>
            {
                var options = context.GetRequiredService<IOptions<MessageBusOptions>>().Value;
                var provider = configuration["MessageBus:Provider"] ?? options.Provider;

                if (!provider.Equals("AzureServiceBus", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                var connectionStringValue = configuration[options.AzureServiceBus.ConnectionString];

                cfg.Host(connectionStringValue);
                cfg.ConfigureEndpoints(context);

                cfg.UseMessageRetry(r => r.Exponential(
                    retryLimit: 5,
                    minInterval: TimeSpan.FromSeconds(1),
                    maxInterval: TimeSpan.FromSeconds(30),
                    intervalDelta: TimeSpan.FromSeconds(5)
                ));

                cfg.UseInMemoryOutbox();
            });
        });

        return services;
    }
}
