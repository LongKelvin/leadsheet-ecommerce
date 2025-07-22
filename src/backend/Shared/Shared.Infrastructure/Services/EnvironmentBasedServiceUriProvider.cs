using Microsoft.Extensions.Configuration;
using Shared.Infrastructure.Constants;

namespace Shared.Infrastructure.Services;

/// <summary>
/// Environment-based service URI provider that resolves service endpoints 
/// based on current environment (Development, Docker, Production)
/// Priority: Environment Variables > appsettings.json > defaults
/// </summary>
public class EnvironmentBasedServiceUriProvider : IServiceUriProvider
{
    private readonly IConfiguration _configuration;

    public EnvironmentBasedServiceUriProvider(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public string GetServiceUri(string serviceName)
    {
        // Try to get from environment variable first (highest priority)
        var envKey = GetEnvironmentVariableKey(serviceName);
        var envValue = _configuration[envKey];
        if (!string.IsNullOrEmpty(envValue))
        {
            return envValue;
        }

        // Fallback to appsettings.json ServiceUrls section
        var serviceUri = _configuration[$"ServiceUrls:{serviceName}"];
        if (!string.IsNullOrEmpty(serviceUri))
        {
            return serviceUri;
        }

        // Last fallback to default development URLs
        var defaultUri = GetDefaultDevelopmentUri(serviceName);
        if (!string.IsNullOrEmpty(defaultUri))
        {
            return defaultUri;
        }

        throw new InvalidOperationException(
            $"Missing configuration for service '{serviceName}'. " +
            $"Please ensure '{envKey}' environment variable or 'ServiceUrls:{serviceName}' is configured.");
    }

    private static string GetEnvironmentVariableKey(string serviceName)
    {
        return serviceName switch
        {
            ServiceNames.ApiGateway => ServiceUrlKeys.ApiGateway,
            ServiceNames.UserService => ServiceUrlKeys.UserService,
            ServiceNames.PaymentService => ServiceUrlKeys.PaymentService,
            ServiceNames.OrderService => ServiceUrlKeys.OrderService,
            ServiceNames.LeadService => ServiceUrlKeys.LeadService,
            ServiceNames.FileStorageService => ServiceUrlKeys.FileStorageService,
            _ => $"{serviceName.ToUpperInvariant()}_SERVICE_URL"
        };
    }

    private static string? GetDefaultDevelopmentUri(string serviceName)
    {
        return serviceName switch
        {
            ServiceNames.ApiGateway => $"http://localhost:{ServicePorts.ApiGateway}",
            ServiceNames.UserService => $"http://localhost:{ServicePorts.UserService}",
            ServiceNames.PaymentService => $"http://localhost:{ServicePorts.PaymentService}",
            ServiceNames.OrderService => $"http://localhost:{ServicePorts.OrderService}",
            ServiceNames.LeadService => $"http://localhost:{ServicePorts.LeadService}",
            ServiceNames.FileStorageService => $"http://localhost:{ServicePorts.FileStorageService}",
            _ => null
        };
    }
}
