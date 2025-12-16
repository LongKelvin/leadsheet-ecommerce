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
        // Register configuration options with validation
        services.AddOptions<ProcessingOptions>()
            .Bind(configuration.GetSection(ProcessingOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<RabbitMQOptions>()
            .Bind(configuration.GetSection(RabbitMQOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Register object storage (MinIO) from Shared.Storage SDK
        services.AddObjectStorage(configuration);

        // Register PDF processor service
        services.AddSingleton<IPdfProcessorService, PdfProcessorService>();

        // Register event publisher
        services.AddSingleton<IEventPublisher, RabbitMQEventPublisher>();

        // Register RabbitMQ consumer background service
        services.AddHostedService<RabbitMQConsumerService>();

        return services;
    }
}
