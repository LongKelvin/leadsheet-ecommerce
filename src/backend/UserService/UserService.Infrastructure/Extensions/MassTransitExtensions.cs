using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UserService.Infrastructure.Configuration;
using UserService.Infrastructure.Messaging.MassTransit;

namespace UserService.Infrastructure.Extensions;

/// <summary>
/// MassTransit registration supporting RabbitMQ (local) and Azure Service Bus (production).
/// </summary>
public static class MassTransitExtensions
{
    public static IServiceCollection AddMassTransitMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var messageBusOptions = configuration.GetSection(MessageBusOptions.SectionName).Get<MessageBusOptions>();

        services.AddMassTransit(x =>
        {
            // Register consumers
            x.AddConsumer<FileUploadedEventConsumer>(cfg =>
            {
                cfg.UseInMemoryOutbox();
            });

            x.AddConsumer<UserEmailConfirmationRequestedEventConsumer>(cfg =>
            {
                cfg.UseInMemoryOutbox();
            });

            // Configure transport based on provider
            if (messageBusOptions?.Provider == "AzureServiceBus")
            {
                x.UsingAzureServiceBus((context, cfg) =>
                {
                    var connectionStringKey = messageBusOptions.AzureServiceBusConnectionString ?? "AZURE_SERVICE_BUS_CONNECTION_STRING";
                    var connectionString = configuration[connectionStringKey];

                    cfg.Host(connectionString);

                    cfg.ReceiveEndpoint("file-uploaded", e =>
                    {
                        e.ConfigureConsumer<FileUploadedEventConsumer>(context);
                    });

                    cfg.ReceiveEndpoint("user-email-confirmation", e =>
                    {
                        e.ConfigureConsumer<UserEmailConfirmationRequestedEventConsumer>(context);
                    });

                    cfg.ConfigureEndpoints(context);
                });
            }
            else
            {
                // Default to RabbitMQ
                x.UsingRabbitMq((context, cfg) =>
                {
                    var hostKey = messageBusOptions?.Host ?? "RABBITMQ_HOST";
                    var usernameKey = messageBusOptions?.Username ?? "RABBITMQ_USER";
                    var passwordKey = messageBusOptions?.Password ?? "RABBITMQ_PASS";

                    var host = configuration[hostKey] ?? "localhost";
                    var username = configuration[usernameKey] ?? "guest";
                    var password = configuration[passwordKey] ?? "guest";

                    cfg.Host(host, messageBusOptions?.VirtualHost ?? "/", h =>
                    {
                        h.Username(username);
                        h.Password(password);
                    });

                    cfg.ReceiveEndpoint("userservice-file-uploaded", e =>
                    {
                        e.ConfigureConsumer<FileUploadedEventConsumer>(context);
                    });

                    cfg.ReceiveEndpoint("userservice-email-confirmation", e =>
                    {
                        e.ConfigureConsumer<UserEmailConfirmationRequestedEventConsumer>(context);
                    });

                    cfg.ConfigureEndpoints(context);
                });
            }
        });

        return services;
    }
}
