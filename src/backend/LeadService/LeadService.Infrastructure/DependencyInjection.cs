using LeadService.Application.Events.Handlers;
using LeadService.Application.Interfaces;
using LeadService.Domain.Interfaces;
using LeadService.Domain.Repositories;
using LeadService.Infrastructure.Messaging;
using LeadService.Infrastructure.Persistence;
using LeadService.Infrastructure.Persistence.Repositories;
using LeadService.Infrastructure.Repositories;
using LeadService.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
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
        // Core Infrastructure
        services.AddDatabase(configuration);
        services.AddRepositories();
        
        // Service Communication
        services.AddServiceCommunication(); // From shared infrastructure
        services.AddFileStorageClient();
        
        // Messaging (Event-driven integration)
        services.AddMessagingServices(configuration);
        
        // Data seeding
        services.AddDataSeeding();
        
        // Core CRUD services  
        services.AddCoreServices();

        return services;
    }

    private static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = BuildPostgresConnectionString();
        
        // Configure NpgsqlDataSourceBuilder for optimal performance
        var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
        dataSourceBuilder.EnableDynamicJson();
        var dataSource = dataSourceBuilder.Build();

        services.AddDbContext<LeadServiceDbContext>(options =>
        {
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

    private static string BuildPostgresConnectionString()
    {
        return PostgresConnectionStringBuilder.BuildPostgresConnection(
            Environment.GetEnvironmentVariable("POSTGRES_HOST") ?? "localhost",
            Environment.GetEnvironmentVariable("POSTGRES_PORT")!,
            Environment.GetEnvironmentVariable("LEAD_DB_NAME")!,
            Environment.GetEnvironmentVariable("POSTGRES_USER")!,
            Environment.GetEnvironmentVariable("POSTGRES_PASSWORD")!);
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
    /// Configures messaging services for event-driven integration following UserService pattern.
    /// </summary>
    private static IServiceCollection AddMessagingServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Configure RabbitMQ options using double-indirection pattern
        services.Configure<RabbitMQOptions>(options =>
        {
            var rabbitMqOptions = CreateRabbitMqOptions(configuration);
            options.HostName = rabbitMqOptions.HostName;
            options.Port = rabbitMqOptions.Port;
            options.UserName = rabbitMqOptions.UserName;
            options.Password = rabbitMqOptions.Password;
            options.ExchangeName = rabbitMqOptions.ExchangeName;
            options.VirtualHost = rabbitMqOptions.VirtualHost;
            options.QueueName = rabbitMqOptions.QueueName;
        });
        
        // Register as singleton for direct injection (backwards compatibility)
        var rabbitMqOptions = CreateRabbitMqOptions(configuration);
        services.AddSingleton(rabbitMqOptions);
        
        // Configure SheetProcessing RabbitMQ options for Python SheetImageService integration
        var sheetProcessingOptions = CreateSheetProcessingRabbitMqOptions(configuration);
        services.AddSingleton(sheetProcessingOptions);

        // Register event handlers
        services.AddScoped<FileUploadedIntegrationEventHandler>();
        services.AddScoped<FileReplacedIntegrationEventHandler>();
        services.AddScoped<SheetPreviewGeneratedEventHandler>();

        // Register background service for consuming events
        services.AddHostedService<FileUploadedEventConsumer>();
        services.AddHostedService<FileReplacedEventConsumer>();
        services.AddHostedService<SheetPreviewGeneratedEventConsumer>();

        return services;
    }

    /// <summary>
    /// Creates SheetProcessing RabbitMQ options using double-indirection configuration pattern.
    /// Used for consuming sheet preview generation events from Python SheetImageService.
    /// </summary>
    private static SheetProcessingRabbitMQOptions CreateSheetProcessingRabbitMqOptions(IConfiguration config)
    {
        var sheetProcessingSection = config.GetSection("SheetProcessing");

        // For Development, use direct values. For Production, use double-indirection
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        
        if (environment == "Development")
        {
            return new SheetProcessingRabbitMQOptions
            {
                HostName = sheetProcessingSection["Host"] ?? "localhost",
                Port = int.TryParse(sheetProcessingSection["Port"], out var port) ? port : 5672,
                UserName = sheetProcessingSection["User"] ?? "guest",
                Password = sheetProcessingSection["Pass"] ?? "guest",
                ExchangeName = sheetProcessingSection["Exchange"] ?? "sheetprocessing.events",
                QueueName = "leadservice.sheet.preview.generated" // LeadService specific queue for sheet processing
            };
        }
        else
        {
            // Production: Follow double-indirection pattern from coding instructions
            var envHostKey = sheetProcessingSection["Host"];
            var envPortKey = sheetProcessingSection["Port"];
            var envUserKey = sheetProcessingSection["User"];
            var envPassKey = sheetProcessingSection["Pass"];
            var exchangeName = sheetProcessingSection["Exchange"];

            return new SheetProcessingRabbitMQOptions
            {
                HostName = config[envHostKey!] ?? "localhost",
                Port = int.TryParse(config[envPortKey!], out var port) ? port : 5672,
                UserName = config[envUserKey!] ?? "guest",
                Password = config[envPassKey!] ?? "guest",
                ExchangeName = exchangeName ?? "sheetprocessing.events",
                QueueName = "leadservice.sheet.preview.generated" // LeadService specific queue for sheet processing
            };
        }
    }

    /// <summary>
    /// Creates RabbitMQ options using double-indirection configuration pattern.
    /// </summary>
    private static RabbitMQOptions CreateRabbitMqOptions(IConfiguration config)
    {
        var rabbitSection = config.GetSection("RabbitMq");

        // For Development, use direct values. For Production, use double-indirection
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        
        if (environment == "Development")
        {
            return new RabbitMQOptions
            {
                HostName = rabbitSection["Host"] ?? "localhost",
                Port = int.TryParse(rabbitSection["Port"], out var port) ? port : 5672,
                UserName = rabbitSection["User"] ?? "guest",
                Password = rabbitSection["Pass"] ?? "guest",
                ExchangeName = rabbitSection["Exchange"] ?? "filestorage.events",
                QueueName = "leadservice.file.uploaded" // LeadService specific queue
            };
        }
        else
        {
            // Production: Follow double-indirection pattern from coding instructions
            var envHostKey = rabbitSection["Host"];
            var envPortKey = rabbitSection["Port"];
            var envUserKey = rabbitSection["User"];
            var envPassKey = rabbitSection["Pass"];
            var exchangeName = rabbitSection["Exchange"];

            return new RabbitMQOptions
            {
                HostName = config[envHostKey!] ?? "localhost",
                Port = int.TryParse(config[envPortKey!], out var port) ? port : 5672,
                UserName = config[envUserKey!] ?? "guest",
                Password = config[envPassKey!] ?? "guest",
                ExchangeName = exchangeName ?? "filestorage.events",
                QueueName = "leadservice.file.uploaded" // LeadService specific queue
            };
        }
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
