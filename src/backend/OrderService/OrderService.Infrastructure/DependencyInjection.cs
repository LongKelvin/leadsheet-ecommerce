using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using OrderService.Application.Repositories;
using OrderService.Application.Services;
using OrderService.Domain.Repositories;
using OrderService.Infrastructure.Configuration;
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
        // Register and validate all Options with fail-fast startup validation
        services.AddConfigurationOptions(configuration);

        // Register DbContext with PostgreSQL using Options pattern
        services.AddDbContext<OrderDbContext>((serviceProvider, options) =>
        {
            var dbOptions = serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
            options.UseNpgsql(dbOptions.OrderDbContext, npgsqlOptions =>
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

        // Register HTTP clients for external services using Options pattern
        services.AddHttpClient<ILeadServiceClient, LeadServiceClient>((serviceProvider, client) =>
        {
            var servicesOptions = serviceProvider.GetRequiredService<IOptions<ServicesOptions>>().Value;
            client.BaseAddress = new Uri(servicesOptions.LeadService.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        services.AddHttpClient<IUserServiceClient, UserServiceClient>((serviceProvider, client) =>
        {
            var servicesOptions = serviceProvider.GetRequiredService<IOptions<ServicesOptions>>().Value;
            client.BaseAddress = new Uri(servicesOptions.UserService.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        services.AddHttpClient<IPaymentServiceClient, OrderService.Infrastructure.HttpClients.PaymentServiceClient>((serviceProvider, client) =>
        {
            var servicesOptions = serviceProvider.GetRequiredService<IOptions<ServicesOptions>>().Value;
            client.BaseAddress = new Uri(servicesOptions.PaymentService.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        // Register event publisher - use Service Bus if configured, otherwise RabbitMQ
        services.AddSingleton<IEventPublisher>(sp =>
        {
            var serviceBusOptions = sp.GetRequiredService<IOptions<ServiceBusOptions>>().Value;
            
            if (serviceBusOptions.IsConfigured)
            {
                var logger = sp.GetRequiredService<ILogger<ServiceBusEventPublisher>>();
                return new ServiceBusEventPublisher(sp.GetRequiredService<IOptions<ServiceBusOptions>>(), logger);
            }
            else
            {
                var logger = sp.GetRequiredService<ILogger<RabbitMQEventPublisher>>();
                var options = sp.GetRequiredService<IOptions<RabbitMQOptions>>();
                return new RabbitMQEventPublisher(options, logger, options.Value.Exchange);
            }
        });

        // Register RabbitMQ messaging services
        services.AddMessagingServices();

        // Register mock payment service for testing
        var paymentMode = configuration["Payment:Mode"] ?? "mock";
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

        // Health checks using Options pattern
        services.AddHealthChecks()
            .AddNpgSql(sp => sp.GetRequiredService<IOptions<DatabaseOptions>>().Value.OrderDbContext, name: "database");

        return services;
    }

    #region Configuration Options

    private static IServiceCollection AddConfigurationOptions(this IServiceCollection services, IConfiguration configuration)
    {
        // Database connection string
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // RabbitMQ credentials
        services.AddOptions<RabbitMQOptions>()
            .Bind(configuration.GetSection(RabbitMQOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Azure Service Bus (optional - for Azure deployments)
        services.AddOptions<ServiceBusOptions>()
            .Bind(configuration.GetSection(ServiceBusOptions.SectionName));

        // External service URLs
        services.AddOptions<ServicesOptions>()
            .Bind(configuration.GetSection(ServicesOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Authentication (optional validation - may not be set in all environments)
        services.AddOptions<AuthenticationOptions>()
            .Bind(configuration.GetSection(AuthenticationOptions.SectionName));

        return services;
    }

    #endregion Configuration Options

    /// <summary>
    /// Configures RabbitMQ messaging services for consuming payment events.
    /// Also registers Azure Service Bus consumers for Azure deployments.
    /// </summary>
    private static IServiceCollection AddMessagingServices(this IServiceCollection services)
    {
        // Register event handlers
        services.AddScoped<PaymentSucceededEventHandler>();
        services.AddScoped<PaymentFailedEventHandler>();
        services.AddScoped<PaymentRefundedEventHandler>();

        // Register RabbitMQ background services (will skip if Service Bus is configured)
        services.AddHostedService<PaymentSucceededEventConsumer>();
        services.AddHostedService<PaymentFailedEventConsumer>();
        services.AddHostedService<PaymentRefundedEventConsumer>();

        // Register Azure Service Bus consumers (will skip if not configured)
        services.AddHostedService<ServiceBusPaymentSucceededConsumer>();
        services.AddHostedService<ServiceBusPaymentFailedConsumer>();
        services.AddHostedService<ServiceBusPaymentRefundedConsumer>();

        return services;
    }
}
