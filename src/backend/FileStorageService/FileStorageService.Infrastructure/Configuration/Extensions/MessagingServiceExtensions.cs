using FileStorageService.Domain.Interfaces;
using FileStorageService.Infrastructure.Extensions;
using FileStorageService.Infrastructure.Messaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FileStorageService.Infrastructure.Configuration.Extensions;

public static class MessagingServiceExtensions
{
    public static IServiceCollection AddMessagingServices(this IServiceCollection services, IConfiguration config)
    {
        // Register MassTransit for message bus
        services.AddMassTransitMessaging(config);

        // Register MassTransit-based event publisher
        services.AddScoped<IEventPublisher, MassTransitEventPublisher>();

        return services;
    }
}