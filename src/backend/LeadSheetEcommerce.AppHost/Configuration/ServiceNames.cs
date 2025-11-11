namespace LeadSheetEcommerce.AppHost.Configuration;

/// <summary>
/// Service names constants following the coding instructions pattern.
/// Provides centralized service discovery and naming conventions.
/// </summary>
public static class ServiceNames
{
    // Gateway
    public const string ApiGateway = "apigateway";

    // Core Services
    public const string UserService = "userservice";
    public const string FileStorageService = "filestorage";
    public const string LeadService = "leadservice";
    public const string PaymentService = "paymentservice";
    public const string OrderService = "orderservice";

    // Infrastructure
    public const string PostgreSQL = "postgres";
    public const string Redis = "redis";
    public const string RabbitMQ = "rabbitmq";
    public const string Elasticsearch = "elasticsearch";
    public const string MinIO = "minio";
    public const string PgAdmin = "pgadmin";

    // Database Names
    public static class Databases
    {
        public const string Users = "leadsheet-users";
        public const string Files = "leadsheet-files";
        public const string Content = "leadsheet-content";
        public const string Orders = "leadsheet-orders";
        public const string Payments = "leadsheet-payments";
    }

    // MinIO Buckets
    public static class Buckets
    {
        public const string Files = "leadsheet-files-dev";
        public const string UserFiles = "leadsheet-user-files-dev";
    }
}
