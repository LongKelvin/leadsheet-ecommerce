using LeadService.Application.Common;
using LeadService.Application.Events.Handlers;
using LeadService.Application.Interfaces;
using LeadService.Domain.Interfaces;
using LeadService.Domain.Repositories;
using LeadService.Infrastructure.Configuration;
using LeadService.Infrastructure.Messaging;
using LeadService.Infrastructure.Persistence;
using LeadService.Infrastructure.Persistence.Repositories;
using LeadService.Infrastructure.Repositories;
using LeadService.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Options;
using Npgsql;
using Polly;
using Polly.Extensions.Http;
using Shared.Infrastructure.Constants;
using Shared.Infrastructure.Extensions;
using Shared.Infrastructure.Services;

namespace LeadService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Register configuration options with validation
        services.AddConfigurationOptions(configuration);
        
        // Core Infrastructure
        services.AddDatabase();
        services.AddRepositories();
        
        // Service Communication
        services.AddServiceCommunication(); // From shared infrastructure
        services.AddFileStorageClient();
        
        // Messaging (Event-driven integration)
        services.AddMessagingServices();
        
        // Data seeding
        services.AddDataSeeding();
        
        // Core CRUD services  
        services.AddCoreServices();

        return services;
    }

    /// <summary>
    /// Registers all configuration Options with fail-fast validation
    /// </summary>
    private static IServiceCollection AddConfigurationOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<RabbitMQOptions>()
            .Bind(configuration.GetSection(RabbitMQOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<SheetProcessingRabbitMQOptions>()
            .Bind(configuration.GetSection(SheetProcessingRabbitMQOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Azure Service Bus options (preferred for Azure deployments)
        services.AddOptions<ServiceBusOptions>()
            .Bind(configuration.GetSection(ServiceBusOptions.SectionName));

        services.AddOptions<RedisOptions>()
            .Bind(configuration.GetSection(RedisOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<FileStorageServiceOptions>()
            .Bind(configuration.GetSection(FileStorageServiceOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<StorageOptions>()
            .Bind(configuration.GetSection(StorageOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    private static IServiceCollection AddDatabase(this IServiceCollection services)
    {
        // Use Options pattern for database configuration
        services.AddDbContext<LeadServiceDbContext>((serviceProvider, options) =>
        {
            var dbOptions = serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
            
            // Configure NpgsqlDataSourceBuilder for optimal performance
            var dataSourceBuilder = new NpgsqlDataSourceBuilder(dbOptions.UserDbContext);
            dataSourceBuilder.EnableDynamicJson();
            var dataSource = dataSourceBuilder.Build();

            options.UseNpgsql(dataSource, npgsqlOptions =>
            {
                npgsqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorCodesToAdd: null);
            });
            
            // Enable detailed errors only in development
            var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
            if (environment == "Development")
            {
                options.EnableDetailedErrors();
                options.EnableSensitiveDataLogging();
            }
            
            options.EnableServiceProviderCaching();
        });

        return services;
    }

    private static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<ILeadSheetRepository, LeadSheetRepository>();

        // Core pricing repositories
        services.AddScoped<ILeadSheetPricingRepository, LeadSheetPricingRepository>();
        services.AddScoped<ICurrencyRepository, CurrencyRepository>();
        services.AddScoped<IPriceHistoryRepository, PriceHistoryRepository>();
        services.AddScoped<IPromotionalPricingRepository, PromotionalPricingRepository>();
        services.AddScoped<IBulkPricingTierRepository, BulkPricingTierRepository>();
        
        return services;
    }

    /// <summary>
    /// Registers the FileStorageService HTTP client with resilience patterns.
    /// Includes JWT token propagation, service discovery, and Polly retry policies.
    /// </summary>
    private static IServiceCollection AddFileStorageClient(this IServiceCollection services)
    {
        // Register JWT token propagation handler
        services.AddTransient<JwtTokenPropagationHandler>();

        // Configure HttpClient for FileStorageService with Polly retry policies
        services.AddHttpClient<IFileStorageClient, FileStorageClient>(ServiceNames.FileStorageService, (serviceProvider, client) =>
        {
            var uriProvider = serviceProvider.GetRequiredService<IServiceUriProvider>();
            client.BaseAddress = new Uri(uriProvider.GetServiceUri(ServiceNames.FileStorageService));
            client.Timeout = TimeSpan.FromMinutes(5); // Longer timeout for file operations
        })
        .AddHttpMessageHandler<JwtTokenPropagationHandler>()
        .AddPolicyHandler(GetRetryPolicy())
        .AddPolicyHandler(GetCircuitBreakerPolicy());

        return services;
    }

    /// <summary>
    /// Gets a retry policy with exponential backoff for transient failures.
    /// </summary>
    private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError() // HttpRequestException and 5XX and 408
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    // Log retry attempt (would use ILogger in production)
                    System.Diagnostics.Debug.WriteLine($"FileStorageService retry {retryCount} after {timespan} seconds");
                });
    }

    /// <summary>
    /// Gets a circuit breaker policy to prevent cascading failures.
    /// </summary>
    private static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy()
    {
        return HttpPolicyExtensions
            .HandleTransientHttpError()
            .CircuitBreakerAsync(
                handledEventsAllowedBeforeBreaking: 3,
                durationOfBreak: TimeSpan.FromSeconds(30),
                onBreak: (result, duration) =>
                {
                    System.Diagnostics.Debug.WriteLine($"FileStorageService circuit breaker opened for {duration} seconds");
                },
                onReset: () =>
                {
                    System.Diagnostics.Debug.WriteLine("FileStorageService circuit breaker closed");
                });
    }

    /// <summary>
    /// Configures messaging services for event-driven integration using Options pattern.
    /// Auto-detects environment: uses Azure Service Bus if configured, otherwise RabbitMQ.
    /// </summary>
    private static IServiceCollection AddMessagingServices(this IServiceCollection services)
    {
        // Register event handlers
        services.AddScoped<FileUploadedIntegrationEventHandler>();
        services.AddScoped<FileReplacedIntegrationEventHandler>();
        services.AddScoped<SheetPreviewGeneratedEventHandler>();

        // Register Azure Service Bus consumers (preferred for Azure deployments)
        // These will auto-detect if ServiceBus is configured and skip if not
        services.AddHostedService<ServiceBusFileUploadedConsumer>();
        services.AddHostedService<ServiceBusFileReplacedConsumer>();
        services.AddHostedService<ServiceBusSheetPreviewGeneratedConsumer>();

        // Register RabbitMQ consumers (for local development)
        // These will be used when Service Bus is not configured
        services.AddHostedService<FileUploadedEventConsumer>();
        services.AddHostedService<FileReplacedEventConsumer>();
        services.AddHostedService<SheetPreviewGeneratedEventConsumer>();

        return services;
    }

    /// <summary>
    /// Registers the DatabaseSeeder for initial data seeding
    /// </summary>
    private static IServiceCollection AddDataSeeding(this IServiceCollection services)
    {
        services.AddScoped<Data.DatabaseSeeder>();
        return services;
    }
    
    /// <summary>
    /// Registers CRUD services for core reference data entities
    /// </summary>
    private static IServiceCollection AddCoreServices(this IServiceCollection services)
    {
        services.AddScoped<Application.Interfaces.IGenreService, Services.GenreService>();
        services.AddScoped<Application.Interfaces.IMusicalKeyService, Services.MusicalKeyService>();
        services.AddScoped<Application.Interfaces.IPersonService, Services.PersonService>();
        services.AddScoped<Application.Interfaces.ITagService, Services.TagService>();
        services.AddScoped<Domain.Services.PricingService>();
        return services;
    }
}
