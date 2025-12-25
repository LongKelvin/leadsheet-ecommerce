using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure.Constants;
using Shared.Infrastructure.Services;

namespace Shared.Infrastructure.Extensions;

/// <summary>
/// Extension methods for configuring service communication in microservices
/// </summary>
public static class ServiceCommunicationExtensions
{
    /// <summary>
    /// Adds service URI provider and configures HttpClient for known services
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddServiceCommunication(this IServiceCollection services)
    {
        // Register the service URI provider
        services.AddSingleton<IServiceUriProvider, EnvironmentBasedServiceUriProvider>();

        // Configure HttpClients for known services using constants
        services.AddHttpClient(ServiceNames.UserService, (serviceProvider, client) =>
        {
            var uriProvider = serviceProvider.GetRequiredService<IServiceUriProvider>();
            client.BaseAddress = new Uri(uriProvider.GetServiceUri(ServiceNames.UserService));
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        services.AddHttpClient(ServiceNames.PaymentService, (serviceProvider, client) =>
        {
            var uriProvider = serviceProvider.GetRequiredService<IServiceUriProvider>();
            client.BaseAddress = new Uri(uriProvider.GetServiceUri(ServiceNames.PaymentService));
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        services.AddHttpClient(ServiceNames.OrderService, (serviceProvider, client) =>
        {
            var uriProvider = serviceProvider.GetRequiredService<IServiceUriProvider>();
            client.BaseAddress = new Uri(uriProvider.GetServiceUri(ServiceNames.OrderService));
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        services.AddHttpClient(ServiceNames.LeadService, (serviceProvider, client) =>
        {
            var uriProvider = serviceProvider.GetRequiredService<IServiceUriProvider>();
            client.BaseAddress = new Uri(uriProvider.GetServiceUri(ServiceNames.LeadService));
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        services.AddHttpClient(ServiceNames.FileStorageService, (serviceProvider, client) =>
        {
            var uriProvider = serviceProvider.GetRequiredService<IServiceUriProvider>();
            client.BaseAddress = new Uri(uriProvider.GetServiceUri(ServiceNames.FileStorageService));
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        services.AddHttpClient(ServiceNames.ApiGateway, (serviceProvider, client) =>
        {
            var uriProvider = serviceProvider.GetRequiredService<IServiceUriProvider>();
            client.BaseAddress = new Uri(uriProvider.GetServiceUri(ServiceNames.ApiGateway));
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        return services;
    }

    /// <summary>
    /// Adds a custom HttpClient for a specific service
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="serviceName">Name of the service (use ServiceNames constants)</param>
    /// <param name="configureClient">Optional client configuration</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddServiceHttpClient(this IServiceCollection services, 
        string serviceName, 
        Action<HttpClient>? configureClient = null)
    {
        services.AddHttpClient(serviceName, (serviceProvider, client) =>
        {
            var uriProvider = serviceProvider.GetRequiredService<IServiceUriProvider>();
            client.BaseAddress = new Uri(uriProvider.GetServiceUri(serviceName));
            client.Timeout = TimeSpan.FromSeconds(30);
            
            configureClient?.Invoke(client);
        });

        return services;
    }
}
