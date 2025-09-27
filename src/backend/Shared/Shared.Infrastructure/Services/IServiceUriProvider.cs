namespace Shared.Infrastructure.Services;

/// <summary>
/// Provides service URIs based on environment configuration for flexible service-to-service communication
/// </summary>
public interface IServiceUriProvider
{
    /// <summary>
    /// Gets the base URI for a service based on current environment configuration
    /// </summary>
    /// <param name="serviceName">Name of the service (e.g., "UserService", "PaymentService")</param>
    /// <returns>Base URI for the service</returns>
    string GetServiceUri(string serviceName);
}
