using NotificationService.Application.Handlers;
using NotificationService.Application.Services;
using NotificationService.Domain.Repositories;
using NotificationService.Infrastructure.Email;
using NotificationService.Infrastructure.Messaging;
using NotificationService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace NotificationService.Infrastructure;

/// <summary>
/// Infrastructure layer dependency injection configuration.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Build PostgreSQL connection string
        var connectionString = BuildPostgresConnectionString(configuration);

        // Register DbContext
        services.AddDbContext<NotificationDbContext>(options =>
        {
            options.UseNpgsql(connectionString, npgsqlOptions =>
            {
                npgsqlOptions.MigrationsAssembly(typeof(NotificationDbContext).Assembly.FullName);
                npgsqlOptions.CommandTimeout(30);
                npgsqlOptions.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorCodesToAdd: null);
            });

            var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
            if (environment == "Development")
            {
                options.EnableSensitiveDataLogging();
                options.EnableDetailedErrors();
            }
        });

        // Register repository
        services.AddScoped<IEmailNotificationRepository, EmailNotificationRepository>();

        // Register email service based on configuration
        var emailModeKey = configuration["Email:Mode"] ?? "console";
        var emailMode = GetConfigValue(configuration, emailModeKey, "console");
        Console.WriteLine($"[NotificationService] Email:Mode key = '{emailModeKey}', resolved value = '{emailMode}'");
        
        if (emailMode.Equals("smtp", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("[NotificationService] Using SMTP email service");
            services.AddScoped<IEmailService, SmtpEmailService>();
        }
        else
        {
            // Default to console for development
            Console.WriteLine("[NotificationService] Using Console email service (development mode)");
            services.AddScoped<IEmailService, ConsoleEmailService>();
        }

        // Register RabbitMQ services
        services.AddMessagingServices(configuration);

        // Register handlers
        services.AddScoped<FileDeliveryPreparedEventHandler>();

        // Health checks
        services.AddHealthChecks()
            .AddNpgSql(connectionString, name: "database");

        return services;
    }

    private static IServiceCollection AddMessagingServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Configure RabbitMQ options
        var rabbitMqOptions = CreateRabbitMqOptions(configuration);
        services.AddSingleton(rabbitMqOptions);

        // Register background consumer
        services.AddHostedService<FileDeliveryPreparedEventConsumer>();

        return services;
    }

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
            FileDeliveryExchange = "filedelivery.events",
            FileDeliveryPreparedQueue = "notification.filedelivery.prepared"
        };
    }

    private static string BuildPostgresConnectionString(IConfiguration configuration)
    {
        var host = GetConfigValue(configuration, configuration["Database:Host"], "localhost");
        var port = GetConfigValue(configuration, configuration["Database:Port"], "5432");
        var database = GetConfigValue(configuration, configuration["Database:Database"], "leadsheet_notifications");
        var username = GetConfigValue(configuration, configuration["Database:Username"], "postgres");
        var password = GetConfigValue(configuration, configuration["Database:Password"], "postgres");

        return $"Host={host};Port={port};Database={database};Username={username};Password={password}";
    }

    private static string GetConfigValue(IConfiguration configuration, string? configValue, string defaultValue)
    {
        if (string.IsNullOrEmpty(configValue))
            return defaultValue;

        if (configValue.All(char.IsUpper) || configValue.Contains('_'))
        {
            return configuration[configValue] ?? defaultValue;
        }

        return configValue;
    }
}
