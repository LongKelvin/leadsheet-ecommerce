namespace LeadSheetEcommerce.AppHost.Configuration;

/// <summary>
/// Service port configuration following the coding instructions pattern.
/// Maintains consistency with launchSettings.json across all microservices.
/// </summary>
public static class ServicePorts
{
    /// <summary>
    /// Development ports (launchSettings.json)
    /// </summary>
    public static class Development
    {
        public const int ApiGateway = 5041;
        public const int UserServiceHttp = 5134;
        public const int UserServiceHttps = 5001;
        public const int FileStorageService = 5240;
        public const int LeadService = 5085;
        public const int PaymentService = 5141;
        public const int OrderService = 5094;
    }

    /// <summary>
    /// Docker container ports
    /// </summary>
    public static class Docker
    {
        public const int ApiGateway = 8000;
        public const int UserService = 5000;
        public const int FileStorageService = 5004;
        public const int LeadService = 5001;
        public const int PaymentService = 5002;
        public const int OrderService = 5003;
    }

    /// <summary>
    /// Infrastructure ports
    /// </summary>
    public static class Infrastructure
    {
        public const int PostgreSQL = 5432;
        public const int PgAdmin = 5050;
        public const int Redis = 6379;
        public const int RabbitMQ = 5672;
        public const int RabbitMQManagement = 15672;
        public const int Elasticsearch = 9200;
        public const int MinIOApi = 9000;
        public const int MinIOConsole = 9001;
    }

    /// <summary>
    /// Aspire Dashboard ports
    /// </summary>
    public static class Aspire
    {
        public const int Dashboard = 18888;
        public const int OtlpEndpoint = 18889;
    }
}
