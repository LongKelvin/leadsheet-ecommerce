using LeadSheetEcommerce.AppHost.Configuration;
using LeadSheetEcommerce.AppHost.Extensions;

var builder = DistributedApplication.CreateBuilder(args);

// ============================================
// DEVELOPMENT WORKAROUND: Disable SSL certificate validation for DCP
// This is required because DCP uses self-signed certificates that aren't trusted by Windows
// WARNING: Remove this in production!
// ============================================
AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);

// Disable SSL certificate validation globally for .NET 9+
Environment.SetEnvironmentVariable("DOTNET_SYSTEM_NET_HTTP_SOCKETSHTTPHANDLER_DANGEROUSACCEPTANYSERVERCERTIFICATEVALIDATOR", "true");

// ============================================
// INFRASTRUCTURE RESOURCES (Containerized)
// ============================================

// PostgreSQL - Single instance with multiple databases
var postgres = builder.AddPostgres("postgres")
    .WithPgAdmin()
    .WithEnvironment("POSTGRES_USER", "leadsheet_user")
    .WithEnvironment("POSTGRES_PASSWORD", "admin@123")
    .WithDataVolume("leadsheet-postgres-data")
    .WithLifetime(ContainerLifetime.Persistent);

// Create individual databases for each service
var userDb = postgres.AddDatabase("leadsheet-users", "leadsheet_users");
var leadDb = postgres.AddDatabase("leadsheet-content", "leadsheet_content");
var orderDb = postgres.AddDatabase("leadsheet-orders", "leadsheet_orders");
var paymentDb = postgres.AddDatabase("leadsheet-payments", "leadsheet_payments");
var fileDb = postgres.AddDatabase("leadsheet-files", "leadsheet_files");

// Redis - Caching and distributed locks
var redis = builder.AddRedis("redis")
    .WithRedisCommander()
    .WithDataVolume("leadsheet-redis-data")
    .WithLifetime(ContainerLifetime.Persistent);

// RabbitMQ - Message bus for event-driven architecture
var rabbitmq = builder.AddRabbitMQ("rabbitmq")
    .WithManagementPlugin()
    .WithEnvironment("RABBITMQ_DEFAULT_USER", "leadsheet_rabbit")
    .WithEnvironment("RABBITMQ_DEFAULT_PASS", "admin@123")
    .WithDataVolume("leadsheet-rabbitmq-data")
    .WithLifetime(ContainerLifetime.Persistent);

// Elasticsearch - Search and analytics
var elasticsearch = builder.AddElasticsearch("elasticsearch")
    .WithDataVolume("leadsheet-elasticsearch-data")
    .WithLifetime(ContainerLifetime.Persistent);

// MinIO - S3-compatible object storage (Custom container)
var minio = builder.AddContainer("minio", "minio/minio")
    .WithHttpEndpoint(port: 9000, targetPort: 9000, name: "api")
    .WithHttpEndpoint(port: 9001, targetPort: 9001, name: "console")
    .WithEnvironment("MINIO_ROOT_USER", "leadsheet_minio")
    .WithEnvironment("MINIO_ROOT_PASSWORD", "admin@123")
    .WithArgs("server", "/data", "--console-address", ":9001")
    .WithBindMount("leadsheet-minio-data", "/data")
    .WithLifetime(ContainerLifetime.Persistent);

// ============================================
// MICROSERVICES
// ============================================

// API Gateway (Ocelot)
var apiGateway = builder.AddProject<Projects.ApiGateway>("apigateway")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithReference(userDb)
    .WithReference(redis)
    .WithReference(rabbitmq)
    .WaitFor(redis)
    .WaitFor(rabbitmq);

// UserService - Authentication, authorization, user management
var userService = builder.AddProject<Projects.UserService_Api>("userservice")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithReference(userDb)
    .WithReference(redis)
    .WithReference(rabbitmq)
    .WithHealthChecks()
    .WaitFor(userDb)
    .WaitFor(redis)
    .WaitFor(rabbitmq);

// LeadService - Leadsheet CRUD, PDF management, search
var leadService = builder.AddProject<Projects.LeadService_Api>("leadservice")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithReference(leadDb)
    .WithReference(redis)
    .WithReference(rabbitmq)
    .WithReference(elasticsearch)
    .WithReference(userService)
    .WithHealthChecks()
    .WaitFor(leadDb)
    .WaitFor(redis)
    .WaitFor(rabbitmq)
    .WaitFor(elasticsearch);

// OrderService - Order processing and fulfillment
var orderService = builder.AddProject<Projects.OrderService_Api>("orderservice")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithReference(orderDb)
    .WithReference(redis)
    .WithReference(rabbitmq)
    .WithReference(userService)
    .WithReference(leadService)
    .WithHealthChecks()
    .WaitFor(orderDb)
    .WaitFor(redis)
    .WaitFor(rabbitmq);

// PaymentService - Stripe/PayPal integration
var paymentService = builder.AddProject<Projects.PaymentService_Api>("paymentservice")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithReference(paymentDb)
    .WithReference(redis)
    .WithReference(rabbitmq)
    .WithReference(userService)
    .WithHealthChecks()
    .WaitFor(paymentDb)
    .WaitFor(redis)
    .WaitFor(rabbitmq);

// FileStorageService - File upload, storage, and retrieval
var fileStorageService = builder.AddProject<Projects.FileStorageService_Api>("filestorage")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithReference(fileDb)
    .WithReference(redis)
    .WithReference(rabbitmq)
    .WithEnvironment("MINIO_ENDPOINT", minio.GetEndpoint("api"))
    .WithEnvironment("MINIO_ACCESS_KEY", "leadsheet_minio")
    .WithEnvironment("MINIO_SECRET_KEY", "admin@123")
    .WithReference(userService)
    .WithHealthChecks()
    .WaitFor(fileDb)
    .WaitFor(redis)
    .WaitFor(rabbitmq)
    .WaitFor(minio);

// ============================================
// SERVICE DEPENDENCIES
// ============================================

// Configure API Gateway to reference all services
apiGateway
    .WithReference(userService)
    .WithReference(leadService)
    .WithReference(orderService)
    .WithReference(paymentService)
    .WithReference(fileStorageService);

// ============================================
// BUILD AND RUN
// ============================================

var app = builder.Build();

await app.RunAsync();
