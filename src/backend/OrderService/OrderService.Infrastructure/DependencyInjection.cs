using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using OrderService.Application.Repositories;
using OrderService.Application.Services;
using OrderService.Domain.Repositories;
using OrderService.Infrastructure.Data;
using OrderService.Infrastructure.Messaging;
using OrderService.Infrastructure.Messaging.Consumers;
using OrderService.Infrastructure.Messaging.Handlers;
using OrderService.Infrastructure.Repositories;
using OrderService.Infrastructure.Services;

namespace OrderService.Infrastructure;

/// <summary>
/// Infrastructure layer dependency injection configuration.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Build PostgreSQL connection string using double-indirection pattern
        var connectionString = BuildPostgresConnectionString(configuration);

        // Register DbContext with PostgreSQL
        services.AddDbContext<OrderDbContext>(options =>
        {
            options.UseNpgsql(connectionString, npgsqlOptions =>
            {
                npgsqlOptions.MigrationsAssembly(typeof(OrderDbContext).Assembly.FullName);
                npgsqlOptions.CommandTimeout(30);
                npgsqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorCodesToAdd: null);
            });

            // Enable sensitive data logging in Development only
            var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
            if (environment == "Development")
            {
                options.EnableSensitiveDataLogging();
                options.EnableDetailedErrors();
            }
        });

        // Register repositories
        services.AddScoped<IOrderRepository, EventStoreRepository>();
        services.AddScoped<Application.Repositories.IOrderReadModelRepository, OrderReadModelRepository>();

        // Register HTTP clients for external services
        var leadServiceUrl = GetConfigValue(configuration, configuration["Services:LeadService:BaseUrl"], "http://localhost:5085");
        services.AddHttpClient<ILeadServiceClient, LeadServiceClient>(client =>
        {
            client.BaseAddress = new Uri(leadServiceUrl);
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        var userServiceUrl = GetConfigValue(configuration, configuration["Services:UserService:BaseUrl"], "http://localhost:5134");
        services.AddHttpClient<IUserServiceClient, UserServiceClient>(client =>
        {
            client.BaseAddress = new Uri(userServiceUrl);
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        // Register Payment Service HTTP client
        var paymentServiceUrl = GetConfigValue(configuration, configuration["Services:PaymentService:BaseUrl"], "http://localhost:5141");
        services.AddHttpClient<IPaymentServiceClient, OrderService.Infrastructure.HttpClients.PaymentServiceClient>(client =>
        {
            client.BaseAddress = new Uri(paymentServiceUrl);
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        // Register event publisher
        var exchangeName = GetConfigValue(configuration, configuration["RabbitMQ:Exchange"], "order.events");
        services.AddSingleton<IEventPublisher>(sp =>
        {
            var logger = sp.GetRequiredService<ILogger<RabbitMQEventPublisher>>();
            return new RabbitMQEventPublisher(logger, exchangeName);
        });

        // Register RabbitMQ messaging services (direct RabbitMQ.Client, same pattern as LeadService/FileStorageService)
        services.AddMessagingServices(configuration);

        // Register mock payment service for testing
        // TODO: Replace with real payment service integration (Stripe, PayPal, etc.)
        var paymentMode = GetConfigValue(configuration, configuration["Payment:Mode"], "mock");
        switch (paymentMode.ToLowerInvariant())
        {
            case "always-success":
                services.AddScoped<IPaymentService, AlwaysSuccessPaymentService>();
                break;
            case "always-fail":
                services.AddScoped<IPaymentService, AlwaysFailPaymentService>();
                break;
            case "mock":
            default:
                services.AddScoped<IPaymentService, MockPaymentService>();
                break;
        }

        // Health checks
        services.AddHealthChecks()
            .AddNpgSql(connectionString, name: "database");

        return services;
    }

    /// <summary>
    /// Configures RabbitMQ messaging services for consuming payment events.
    /// Follows the same pattern as LeadService and FileStorageService.
    /// </summary>
    private static IServiceCollection AddMessagingServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Configure RabbitMQ options
        var rabbitMqOptions = CreateRabbitMqOptions(configuration);
        services.AddSingleton(rabbitMqOptions);

        // Register event handlers
        services.AddScoped<PaymentSucceededEventHandler>();
        services.AddScoped<PaymentFailedEventHandler>();
        services.AddScoped<PaymentRefundedEventHandler>();

        // Register background services for consuming payment events
        services.AddHostedService<PaymentSucceededEventConsumer>();
        services.AddHostedService<PaymentFailedEventConsumer>();
        services.AddHostedService<PaymentRefundedEventConsumer>();

        return services;
    }

    /// <summary>
    /// Creates RabbitMQ options using double-indirection configuration pattern.
    /// </summary>
    private static RabbitMQOptions CreateRabbitMqOptions(IConfiguration config)
    {
        var rabbitSection = config.GetSection("RabbitMQ");
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");

        if (environment == "Development")
        {
            return new RabbitMQOptions
            {
                HostName = rabbitSection["Host"] ?? "localhost",
                Port = int.TryParse(rabbitSection["Port"], out var port) ? port : 5672,
                UserName = rabbitSection["Username"] ?? "leadsheet_rabbit",
                Password = rabbitSection["Password"] ?? "admin@123",
                VirtualHost = rabbitSection["VirtualHost"] ?? "/",
                // PaymentService uses MassTransit which creates exchanges with namespace:type format
                PaymentSucceededExchange = "PaymentService.Infrastructure.Messaging.Events:PaymentSucceededIntegrationEvent",
                PaymentFailedExchange = "PaymentService.Infrastructure.Messaging.Events:PaymentFailedIntegrationEvent",
                PaymentRefundedExchange = "PaymentService.Infrastructure.Messaging.Events:PaymentRefundedIntegrationEvent",
                PaymentSucceededQueue = "orderservice.payment.succeeded",
                PaymentFailedQueue = "orderservice.payment.failed",
                PaymentRefundedQueue = "orderservice.payment.refunded"
            };
        }
        else
        {
            // Production: Follow double-indirection pattern
            var envHostKey = rabbitSection["Host"];
            var envPortKey = rabbitSection["Port"];
            var envUserKey = rabbitSection["Username"];
            var envPassKey = rabbitSection["Password"];

            return new RabbitMQOptions
            {
                HostName = config[envHostKey!] ?? "localhost",
                Port = int.TryParse(config[envPortKey!], out var port) ? port : 5672,
                UserName = config[envUserKey!] ?? "leadsheet_rabbit",
                Password = config[envPassKey!] ?? "admin@123",
                VirtualHost = "/",
                PaymentSucceededExchange = "PaymentService.Infrastructure.Messaging.Events:PaymentSucceededIntegrationEvent",
                PaymentFailedExchange = "PaymentService.Infrastructure.Messaging.Events:PaymentFailedIntegrationEvent",
                PaymentRefundedExchange = "PaymentService.Infrastructure.Messaging.Events:PaymentRefundedIntegrationEvent",
                PaymentSucceededQueue = "orderservice.payment.succeeded",
                PaymentFailedQueue = "orderservice.payment.failed",
                PaymentRefundedQueue = "orderservice.payment.refunded"
            };
        }
    }

    /// <summary>
    /// Build PostgreSQL connection string using double-indirection pattern.
    /// Example: appsettings.json has "Host": "POSTGRES_HOST", .env has POSTGRES_HOST=localhost.
    /// </summary>
    private static string BuildPostgresConnectionString(IConfiguration configuration)
    {
        var host = GetConfigValue(configuration, configuration["Database:Host"], "localhost");
        var port = GetConfigValue(configuration, configuration["Database:Port"], "5432");
        var database = GetConfigValue(configuration, configuration["Database:Database"], "leadsheet_orders");
        var username = GetConfigValue(configuration, configuration["Database:Username"], "postgres");
        var password = GetConfigValue(configuration, configuration["Database:Password"], "postgres");

        return $"Host={host};Port={port};Database={database};Username={username};Password={password}";
    }

    /// <summary>
    /// Resolve configuration value using double-indirection pattern.
    /// If configValue looks like a key (uppercase or contains underscore), resolve it.
    /// Otherwise, return configValue directly (Development mode).
    /// </summary>
    private static string GetConfigValue(IConfiguration configuration, string? configValue, string defaultValue)
    {
        if (string.IsNullOrEmpty(configValue))
            return defaultValue;

        // If configValue looks like a key (uppercase or contains underscore), resolve it
        if (configValue.All(char.IsUpper) || configValue.Contains('_'))
        {
            return configuration[configValue] ?? defaultValue;
        }

        // Otherwise, return direct value (Development mode)
        return configValue;
    }
}
