using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SheetImageProcessingService.Application.Interfaces;
using SheetImageProcessingService.Infrastructure.Configuration;
using SheetImageProcessingService.Infrastructure.Messaging;
using SheetImageProcessingService.Infrastructure.Services;
using Shared.Storage.Extensions;

namespace SheetImageProcessingService.Infrastructure;

/// <summary>
/// Extension methods for configuring infrastructure services.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds infrastructure layer services to the service collection.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Register and validate all Options with fail-fast startup validation
        services.AddConfigurationOptions(configuration);

        // Register object storage (MinIO) from Shared.Storage SDK
        services.AddObjectStorage(configuration);

        // Register PDF processor service
        services.AddSingleton<IPdfProcessorService, PdfProcessorService>();

        // Register messaging services (Service Bus or RabbitMQ based on configuration)
        services.AddMessaging(configuration);

        return services;
    }

    #region Configuration Options

    private static IServiceCollection AddConfigurationOptions(this IServiceCollection services, IConfiguration configuration)
    {
        // Storage configuration (MinIO credentials)
        services.AddOptions<StorageOptions>()
            .Bind(configuration.GetSection(StorageOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Processing configuration
        services.AddOptions<ProcessingOptions>()
            .Bind(configuration.GetSection(ProcessingOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // ServiceBus configuration (Azure)
        services.AddOptions<ServiceBusOptions>()
            .Bind(configuration.GetSection(ServiceBusOptions.SectionName));

        // RabbitMQ credentials (local development)
        services.AddOptions<RabbitMQOptions>()
            .Bind(configuration.GetSection(RabbitMQOptions.SectionName));

        return services;
    }

    #endregion Configuration Options

    #region Messaging

    private static IServiceCollection AddMessaging(this IServiceCollection services, IConfiguration configuration)
    {
        var serviceBusOptions = configuration.GetSection(ServiceBusOptions.SectionName).Get<ServiceBusOptions>();
        var useServiceBus = !string.IsNullOrEmpty(serviceBusOptions?.ConnectionString);

        if (useServiceBus)
        {
            // Azure Service Bus for production/Azure environments
            services.AddSingleton<IEventPublisher, ServiceBusEventPublisher>();
            services.AddHostedService<ServiceBusConsumerService>();
        }
        else
        {
            // RabbitMQ for local development
            services.AddSingleton<IEventPublisher, RabbitMQEventPublisher>();
            services.AddHostedService<RabbitMQConsumerService>();
        }

        return services;
    }

    #endregion Messaging
}
