using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PaymentService.Application.Interfaces;
using PaymentService.Infrastructure.Configuration;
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
        // Configuration Options with fail-fast validation
        services.AddConfigurationOptions(configuration);

        // Database
        services.AddDatabase();

        // Repositories
        services.AddScoped<IPaymentRepository, PaymentRepository>();

        // Payment providers
        services.AddPaymentProviders();

        // Idempotency service with Redis
        services.AddIdempotencyService();

        // Messaging
        services.AddMessaging();

        return services;
    }

    private static void AddConfigurationOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<RabbitMQOptions>()
            .Bind(configuration.GetSection(RabbitMQOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<ServiceBusOptions>()
            .Bind(configuration.GetSection(ServiceBusOptions.SectionName))
            .ValidateOnStart();

        services.AddOptions<StripeOptions>()
            .Bind(configuration.GetSection(StripeOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<RedisOptions>()
            .Bind(configuration.GetSection(RedisOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<AuthenticationOptions>()
            .Bind(configuration.GetSection(AuthenticationOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
    }

    private static void AddDatabase(this IServiceCollection services)
    {
        services.AddDbContext<PaymentDbContext>((sp, options) =>
        {
            var dbOptions = sp.GetRequiredService<IOptions<DatabaseOptions>>().Value;

            options.UseNpgsql(dbOptions.PaymentDbContext, npgsqlOptions =>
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

    private static void AddPaymentProviders(this IServiceCollection services)
    {
        // Register Stripe provider
        services.AddSingleton<IPaymentProvider, StripePaymentProvider>();

        // Add more providers here as needed:
        // services.AddSingleton<IPaymentProvider, PayPalPaymentProvider>();

        // Register factory
        services.AddSingleton<IPaymentProviderFactory, PaymentProviderFactory>();
    }

    private static void AddMessaging(this IServiceCollection services)
    {
        // Service Bus publisher (used when Service Bus is configured)
        services.AddSingleton<ServiceBusDomainEventPublisher>();
        
        // Domain event publisher (uses Service Bus or RabbitMQ based on configuration)
        services.AddScoped<IDomainEventPublisher, DomainEventPublisher>();

        // Only configure MassTransit/RabbitMQ if not using Azure Service Bus
        // Check if RabbitMQ is disabled (means using Azure Service Bus)
        var sp = services.BuildServiceProvider();
        var rabbitMqOptions = sp.GetService<IOptions<RabbitMQOptions>>()?.Value;
        
        if (rabbitMqOptions?.HostName?.Equals("disabled", StringComparison.OrdinalIgnoreCase) != true)
        {
            // RabbitMQ is enabled, configure MassTransit
            services.AddMassTransit(x =>
            {
                x.UsingRabbitMq((context, cfg) =>
                {
                    var options = context.GetRequiredService<IOptions<RabbitMQOptions>>().Value;

                    cfg.Host(options.HostName, (ushort)options.Port, options.VirtualHost, h =>
                    {
                        h.Username(options.UserName);
                        h.Password(options.Password);
                    });

                    cfg.ConfigureEndpoints(context);
                });
            });
        }
    }

    private static void AddIdempotencyService(this IServiceCollection services)
    {
        // Register Redis cache with service provider to resolve options
        services.AddSingleton<Microsoft.Extensions.Caching.Distributed.IDistributedCache>(sp =>
        {
            var redisOptions = sp.GetRequiredService<IOptions<RedisOptions>>().Value;
            var cacheOptions = new StackExchange.Redis.ConfigurationOptions();
            
            // Parse connection string
            var connection = StackExchange.Redis.ConnectionMultiplexer.Connect(redisOptions.ConnectionString);
            
            return new Microsoft.Extensions.Caching.StackExchangeRedis.RedisCache(
                Microsoft.Extensions.Options.Options.Create(new Microsoft.Extensions.Caching.StackExchangeRedis.RedisCacheOptions
                {
                    Configuration = redisOptions.ConnectionString,
                    InstanceName = "PaymentService:"
                }));
        });

        services.AddScoped<IIdempotencyService, RedisIdempotencyService>();
    }
}
