using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using LeadService.Infrastructure.Configuration;
using LeadService.Infrastructure.Messaging;

namespace LeadService.Infrastructure.Extensions;

public static class MassTransitExtensions
{
    public static IServiceCollection AddMassTransitMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddMassTransit(x =>
        {
            // Register MassTransit consumers
            x.AddConsumer<Messaging.FileUploadedEventConsumer>();
            x.AddConsumer<Messaging.FileReplacedEventConsumer>();
            x.AddConsumer<Messaging.SheetPreviewGeneratedEventConsumer>();

            var provider = configuration["MessageBus:Provider"];

            if (provider?.Equals("AzureServiceBus", StringComparison.OrdinalIgnoreCase) == true)
            {
                x.UsingAzureServiceBus((context, cfg) =>
                {
                    var options = context.GetRequiredService<IOptions<MessageBusOptions>>().Value;
                    var connectionStringValue = configuration[options.AzureServiceBus.ConnectionString];

                    cfg.Host(connectionStringValue);

                    cfg.UseMessageRetry(r => r.Exponential(
                        retryLimit: 5,
                        minInterval: TimeSpan.FromSeconds(1),
                        maxInterval: TimeSpan.FromSeconds(30),
                        intervalDelta: TimeSpan.FromSeconds(5)
                    ));

                    cfg.UseInMemoryOutbox();
                    cfg.ConfigureEndpoints(context);
                });
            }
            else
            {
                x.UsingRabbitMq((context, cfg) =>
                {
                    var options = context.GetRequiredService<IOptions<MessageBusOptions>>().Value;
                    
                    var hostValue = configuration[options.RabbitMQ.Host] ?? "localhost";
                    var usernameValue = configuration[options.RabbitMQ.Username] ?? "guest";
                    var passwordValue = configuration[options.RabbitMQ.Password] ?? "guest";
                    var virtualHostValue = configuration[options.RabbitMQ.VirtualHost] ?? "/";

                    cfg.Host(hostValue, virtualHostValue, h =>
                    {
                        h.Username(usernameValue);
                        h.Password(passwordValue);
                    });

                    cfg.UseMessageRetry(r => r.Exponential(
                        retryLimit: 5,
                        minInterval: TimeSpan.FromSeconds(1),
                        maxInterval: TimeSpan.FromSeconds(30),
                        intervalDelta: TimeSpan.FromSeconds(5)
                    ));

                    cfg.UseInMemoryOutbox();
                    cfg.ConfigureEndpoints(context);
                });
            }
        });

        return services;
    }
}
