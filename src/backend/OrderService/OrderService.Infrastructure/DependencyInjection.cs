using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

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
        // Register event publisher with RabbitMQ options
        var exchangeName = GetConfigValue(configuration, configuration["RabbitMQ:Exchange"], "order.events");
        services.AddSingleton<IEventPublisher>(sp =>
        {
            var logger = sp.GetRequiredService<ILogger<RabbitMQEventPublisher>>();
            var options = sp.GetRequiredService<IOptions<RabbitMQOptions>>();
            return new RabbitMQEventPublisher(options, logger, exchangeName);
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
        
        // Also register as IOptions<RabbitMQOptions> for the event publisher
        services.Configure<RabbitMQOptions>(opts =>
        {
            opts.HostName = rabbitMqOptions.HostName;
            opts.Port = rabbitMqOptions.Port;
            opts.UserName = rabbitMqOptions.UserName;
            opts.Password = rabbitMqOptions.Password;
            opts.VirtualHost = rabbitMqOptions.VirtualHost;
            opts.PaymentSucceededExchange = rabbitMqOptions.PaymentSucceededExchange;
            opts.PaymentFailedExchange = rabbitMqOptions.PaymentFailedExchange;
            opts.PaymentRefundedExchange = rabbitMqOptions.PaymentRefundedExchange;
            opts.PaymentSucceededQueue = rabbitMqOptions.PaymentSucceededQueue;
            opts.PaymentFailedQueue = rabbitMqOptions.PaymentFailedQueue;
            opts.PaymentRefundedQueue = rabbitMqOptions.PaymentRefundedQueue;
        });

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
    /// Creates RabbitMQ options from environment variables and user secrets.
    /// Uses GetConfigValue to resolve keys like "RABBITMQ_HOST" to actual values.
    /// </summary>
    private static RabbitMQOptions CreateRabbitMqOptions(IConfiguration config)
    {
        var rabbitSection = config.GetSection("RabbitMQ");

        var host = GetConfigValue(config, rabbitSection["Host"], "localhost");
        var port = GetConfigValue(config, rabbitSection["Port"], "5672");
        var username = GetConfigValue(config, rabbitSection["Username"], "leadsheet_rabbit");
        var password = GetConfigValue(config, rabbitSection["Password"], "admin@123");
        var virtualHost = GetConfigValue(config, rabbitSection["VirtualHost"], "/");

        return new RabbitMQOptions
        {
            HostName = host,
            Port = int.TryParse(port, out var portNum) ? portNum : 5672,
            UserName = username,
            Password = password,
            VirtualHost = virtualHost,
            // PaymentService uses MassTransit which creates exchanges with namespace:type format
            PaymentSucceededExchange = "PaymentService.Infrastructure.Messaging.Events:PaymentSucceededIntegrationEvent",
            PaymentFailedExchange = "PaymentService.Infrastructure.Messaging.Events:PaymentFailedIntegrationEvent",
            PaymentRefundedExchange = "PaymentService.Infrastructure.Messaging.Events:PaymentRefundedIntegrationEvent",
            PaymentSucceededQueue = "orderservice.payment.succeeded",
            PaymentFailedQueue = "orderservice.payment.failed",
            PaymentRefundedQueue = "orderservice.payment.refunded"
        };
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
