namespace Shared.Infrastructure.Constants;

/// <summary>
/// Defines constant service names for consistent service-to-service communication
/// </summary>
public static class ServiceNames
{
    public const string ApiGateway = "ApiGateway";
    public const string UserService = "UserService";
    public const string PaymentService = "PaymentService";
    public const string OrderService = "OrderService";
    public const string LeadService = "LeadService";
    public const string FileStorageService = "FileStorageService";
}

/// <summary>
/// Defines environment variable keys for service URLs
/// </summary>
public static class ServiceUrlKeys
{
    public const string ApiGateway = "APIGATEWAY_SERVICE_URL";
    public const string UserService = "USERSERVICE_SERVICE_URL";
    public const string PaymentService = "PAYMENTSERVICE_SERVICE_URL";
    public const string OrderService = "ORDERSERVICE_SERVICE_URL";
    public const string LeadService = "LEADSERVICE_SERVICE_URL";
    public const string FileStorageService = "FILESTORAGESERVICE_SERVICE_URL";
}

/// <summary>
/// Defines default development ports for services (aligned with launchSettings.json)
/// </summary>
public static class ServicePorts
{
    public const int ApiGateway = 5041;
    public const int UserService = 5134;
    public const int PaymentService = 5085;
    public const int OrderService = 5141;
    public const int LeadService = 5094;
    public const int FileStorageService = 5240;
    
    /// <summary>
    /// Docker ports (for Docker Compose environment)
    /// </summary>
    public static class Docker
    {
        public const int ApiGateway = 8000;
        public const int UserService = 5000;
        public const int PaymentService = 5001;
        public const int OrderService = 5002;
        public const int LeadService = 5003;
        public const int FileStorageService = 5240; // Aligned with development
    }
}
