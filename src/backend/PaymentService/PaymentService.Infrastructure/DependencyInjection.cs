using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PaymentService.Application.Interfaces;
using PaymentService.Infrastructure.Data;
using PaymentService.Infrastructure.Messaging.Publishers;
using PaymentService.Infrastructure.Providers;
using PaymentService.Infrastructure.Providers.Stripe;
using PaymentService.Infrastructure.Repositories;
using PaymentService.Infrastructure.Services;

namespace PaymentService.Infrastructure;

/// <summary>
/// Infrastructure layer dependency injection configuration.
/// Registers database, providers, messaging, and repository implementations.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Database
        services.AddDatabase(configuration);

        // Repositories
        services.AddScoped<IPaymentRepository, PaymentRepository>();

        // Payment providers
        services.AddPaymentProviders(configuration);

        // Idempotency service with Redis
        services.AddIdempotencyService(configuration);

        // Messaging
        services.AddMessaging(configuration);

        return services;
    }

    private static void AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = BuildConnectionString(configuration);

        services.AddDbContext<PaymentDbContext>(options =>
        {
            options.UseNpgsql(connectionString, npgsqlOptions =>
            {
                npgsqlOptions.MigrationsAssembly(typeof(PaymentDbContext).Assembly.FullName);
                npgsqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorCodesToAdd: null);
            });

            // Enable sensitive data logging in development only
            var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
            if (environment == "Development")
            {
                options.EnableSensitiveDataLogging();
                options.EnableDetailedErrors();
            }
        });
    }

    private static void AddPaymentProviders(this IServiceCollection services, IConfiguration configuration)
    {
        // Register Stripe provider
        services.AddSingleton<IPaymentProvider, StripePaymentProvider>();

        // Add more providers here as needed:
        // services.AddSingleton<IPaymentProvider, PayPalPaymentProvider>();

        // Register factory
        services.AddSingleton<IPaymentProviderFactory, PaymentProviderFactory>();
    }

    private static void AddMessaging(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IDomainEventPublisher, DomainEventPublisher>();

        services.AddMassTransit(x =>
        {
            x.UsingRabbitMq((context, cfg) =>
            {
                var host = configuration["RABBITMQ_HOST"] ?? "localhost";
                var port = int.TryParse(configuration["RABBITMQ_PORT"], out var p) ? p : 5672;
                var username = configuration["RABBITMQ_USER"] ?? "guest";
                var password = configuration["RABBITMQ_PASS"] ?? "guest";

                cfg.Host(host, (ushort)port, "/", h =>
                {
                    h.Username(username);
                    h.Password(password);
                });

                cfg.ConfigureEndpoints(context);
            });
        });
    }

    private static void AddIdempotencyService(this IServiceCollection services, IConfiguration configuration)
    {
        // Redis configuration for distributed caching
        var redisConnection = configuration["REDIS_CONNECTION_STRING"] ?? "localhost:6379";

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConnection;
            options.InstanceName = "PaymentService:";
        });

        services.AddScoped<IIdempotencyService, RedisIdempotencyService>();
    }

    private static string BuildConnectionString(IConfiguration configuration)
    {
        var host = configuration["POSTGRES_HOST"] ?? "localhost";
        var port = configuration["POSTGRES_PORT"] ?? "5432";
        var database = configuration["PAYMENT_DB_NAME"] ?? "leadsheet_payments";
        var username = configuration["POSTGRES_USER"] ?? "postgres";
        var password = configuration["POSTGRES_PASSWORD"] ?? "admin@123";

        return $"Host={host};Port={port};Database={database};Username={username};Password={password};";
    }
}
