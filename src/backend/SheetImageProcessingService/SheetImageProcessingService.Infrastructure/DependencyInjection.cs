using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SheetImageProcessingService.Application.Interfaces;
using SheetImageProcessingService.Infrastructure.Configuration;
using SheetImageProcessingService.Infrastructure.Extensions;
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

        // Register MassTransit messaging
        services.AddMassTransitMessaging(configuration);

        // Register event publisher
        services.AddScoped<IEventPublisher, MassTransitEventPublisher>();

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

        // MessageBus configuration
        services.AddOptions<MessageBusOptions>()
            .Bind(configuration.GetSection(MessageBusOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    #endregion Configuration Options
}
