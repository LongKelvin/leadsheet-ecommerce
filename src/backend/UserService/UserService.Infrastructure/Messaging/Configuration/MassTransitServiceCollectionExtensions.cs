using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using UserService.Application.Events;
using UserService.Infrastructure.Configuration;
using UserService.Infrastructure.Messaging.Consumers;

namespace UserService.Infrastructure.Messaging.Configuration;

/// <summary>
/// MassTransit configuration for UserService.
/// Supports both RabbitMQ (local dev) and Azure Service Bus (Azure/production).
/// Transport selection is configuration-driven only - no code changes required.
/// </summary>
public static class MassTransitServiceCollectionExtensions
{
    public static IServiceCollection AddMassTransitMessaging(
        this IServiceCollection services,
        IConfiguration configuration,
        ILogger? logger = null)
    {
        // Load messaging options
        var messagingOptions = configuration.GetSection(MessagingOptions.SectionName)
            .Get<MessagingOptions>() ?? new MessagingOptions();

        logger?.LogInformation(
            "Configuring MassTransit with transport: {Transport}, Outbox: {EnableOutbox}",
            messagingOptions.Transport, messagingOptions.EnableOutbox);

        services.AddMassTransit(x =>
        {
            // Register consumers
            x.AddConsumer<EmailConfirmationConsumer>(ConfigureConsumerRetry);
            x.AddConsumer<FileUploadedConsumer>(ConfigureFileConsumerRetry);

            // Configure transport based on environment
            if (messagingOptions.Transport.Equals("AzureServiceBus", StringComparison.OrdinalIgnoreCase))
            {
                ConfigureAzureServiceBus(x, configuration, logger);
            }
            else
            {
                ConfigureRabbitMQ(x, configuration, logger);
            }
        });

        return services;

        // Local function to configure consumer retry policy
        void ConfigureConsumerRetry(IConsumerConfigurator<EmailConfirmationConsumer> cfg)
        {
            cfg.UseMessageRetry(r =>
            {
                // Immediate retries (fast, for transient errors)
                r.Immediate(messagingOptions.ImmediateRetryCount);

                // Incremental retries with exponential backoff (for persistent issues)
                r.Incremental(
                    retryLimit: messagingOptions.IncrementalRetryCount,
                    initialInterval: TimeSpan.FromSeconds(messagingOptions.InitialRetryIntervalSeconds),
                    intervalIncrement: TimeSpan.FromSeconds(messagingOptions.RetryIntervalIncrementSeconds));
            });
        }

        void ConfigureFileConsumerRetry(IConsumerConfigurator<FileUploadedConsumer> cfg)
        {
            cfg.UseMessageRetry(r =>
            {
                // Immediate retries (fast, for transient errors)
                r.Immediate(messagingOptions.ImmediateRetryCount);

                // Incremental retries with exponential backoff (for persistent issues)
                r.Incremental(
                    retryLimit: messagingOptions.IncrementalRetryCount,
                    initialInterval: TimeSpan.FromSeconds(messagingOptions.InitialRetryIntervalSeconds),
                    intervalIncrement: TimeSpan.FromSeconds(messagingOptions.RetryIntervalIncrementSeconds));
            });
        }
    }

    private static void ConfigureRabbitMQ(
        IBusRegistrationConfigurator configurator,
        IConfiguration configuration,
        ILogger? logger)
    {
        var rabbitMqOptions = configuration.GetSection(RabbitMQOptions.SectionName)
            .Get<RabbitMQOptions>();

        if (rabbitMqOptions == null || string.IsNullOrWhiteSpace(rabbitMqOptions.HostName))
        {
            throw new InvalidOperationException(
                $"RabbitMQ configuration section '{RabbitMQOptions.SectionName}' is missing or invalid. " +
                $"Required when Messaging:Transport is set to 'RabbitMQ'.");
        }

        logger?.LogInformation(
            "Configuring RabbitMQ transport: {Host}:{Port}, VirtualHost: {VirtualHost}",
            rabbitMqOptions.HostName, rabbitMqOptions.Port, rabbitMqOptions.VirtualHost ?? "/");

        configurator.UsingRabbitMq((context, cfg) =>
        {
            // Configure RabbitMQ connection
            cfg.Host(rabbitMqOptions.HostName, (ushort)rabbitMqOptions.Port,
                rabbitMqOptions.VirtualHost ?? "/", h =>
                {
                    h.Username(rabbitMqOptions.UserName);
                    h.Password(rabbitMqOptions.Password);
                });

            // Configure message topology (exchange/routing key names)
            // Use explicit entity names to match existing message contracts
            cfg.Message<UserEmailConfirmationRequestedIntegrationEvent>(m =>
            {
                m.SetEntityName("UserEmailConfirmationRequestedIntegrationEvent");
            });

            cfg.Message<FileUploadedIntegrationEvent>(m =>
            {
                m.SetEntityName("FileUploadedIntegrationEvent");
            });

            cfg.Message<UserRegisteredIntegrationEvent>(m =>
            {
                m.SetEntityName("UserRegisteredIntegrationEvent");
            });

            cfg.Message<UserProfileImageUpdatedEvent>(m =>
            {
                m.SetEntityName("UserProfileImageUpdatedEvent");
            });

            // Configure receive endpoints (queues)
            cfg.ReceiveEndpoint("user-service-email-confirmation", e =>
            {
                e.ConfigureConsumer<EmailConfirmationConsumer>(context);

                // Bind to exchange with routing key (matches old RabbitMQ setup)
                e.Bind("UserEmailConfirmationRequestedIntegrationEvent");

                // Circuit breaker: stop consuming after too many failures
                e.UseCircuitBreaker(cb =>
                {
                    cb.TrackingPeriod = TimeSpan.FromMinutes(1);
                    cb.TripThreshold = 15;
                    cb.ActiveThreshold = 10;
                    cb.ResetInterval = TimeSpan.FromMinutes(5);
                });

                // Prefetch count for concurrent message processing
                e.PrefetchCount = 16;
                e.ConcurrentMessageLimit = 10;
            });

            cfg.ReceiveEndpoint("user-service-file-uploaded", e =>
            {
                e.ConfigureConsumer<FileUploadedConsumer>(context);
                
                e.Bind("FileUploadedIntegrationEvent");

                e.UseCircuitBreaker(cb =>
                {
                    cb.TrackingPeriod = TimeSpan.FromMinutes(1);
                    cb.TripThreshold = 15;
                    cb.ActiveThreshold = 10;
                    cb.ResetInterval = TimeSpan.FromMinutes(5);
                });

                e.PrefetchCount = 16;
                e.ConcurrentMessageLimit = 10;
            });

            // Configure endpoints automatically
            cfg.ConfigureEndpoints(context);
        });
    }

    private static void ConfigureAzureServiceBus(
        IBusRegistrationConfigurator configurator,
        IConfiguration configuration,
        ILogger? logger)
    {
        var serviceBusOptions = configuration.GetSection("ServiceBus")
            .Get<ServiceBusOptions>();

        if (serviceBusOptions == null || string.IsNullOrWhiteSpace(serviceBusOptions.ConnectionString))
        {
            throw new InvalidOperationException(
                "Azure Service Bus configuration section 'ServiceBus' is missing or invalid. " +
                "Required when Messaging:Transport is set to 'AzureServiceBus'.");
        }

        logger?.LogInformation("Configuring Azure Service Bus transport");

        configurator.UsingAzureServiceBus((context, cfg) =>
        {
            cfg.Host(serviceBusOptions.ConnectionString);

            // Configure message topology (topic/queue names)
            // Azure Service Bus uses topics with subscriptions
            cfg.Message<UserEmailConfirmationRequestedIntegrationEvent>(m =>
            {
                m.SetEntityName("user-email-confirmation-requested");
            });

            cfg.Message<FileUploadedIntegrationEvent>(m =>
            {
                m.SetEntityName("file-uploaded");
            });

            cfg.Message<UserRegisteredIntegrationEvent>(m =>
            {
                m.SetEntityName("user-registered");
            });

            cfg.Message<UserProfileImageUpdatedEvent>(m =>
            {
                m.SetEntityName("user-profile-image-updated");
            });

            // Configure subscription endpoints
            cfg.SubscriptionEndpoint<UserEmailConfirmationRequestedIntegrationEvent>(
                "user-service-email-confirmation", e =>
                {
                    e.ConfigureConsumer<EmailConfirmationConsumer>(context);

                    // Azure Service Bus specific settings
                    e.MaxDeliveryCount = 10; // After this, moves to dead-letter queue
                    e.LockDuration = TimeSpan.FromMinutes(5);
                    e.MaxConcurrentCalls = 10;
                });

            cfg.SubscriptionEndpoint<FileUploadedIntegrationEvent>(
                "user-service-file-uploaded", e =>
                {
                    e.ConfigureConsumer<FileUploadedConsumer>(context);

                    e.MaxDeliveryCount = 10;
                    e.LockDuration = TimeSpan.FromMinutes(5);
                    e.MaxConcurrentCalls = 10;
                });

            cfg.ConfigureEndpoints(context);
        });
    }
}
