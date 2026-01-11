using NotificationService.Application.Handlers;
using NotificationService.Application.Services;
using NotificationService.Domain.Repositories;
using NotificationService.Infrastructure.Configuration;
using NotificationService.Infrastructure.Email;
using NotificationService.Infrastructure.Messaging;
using NotificationService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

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
        // Configuration Options with fail-fast validation
        services.AddConfigurationOptions(configuration);

        // Database
        services.AddDatabase();

        // Repository
        services.AddScoped<IEmailNotificationRepository, EmailNotificationRepository>();

        // Email service based on configuration
        services.AddEmailService(configuration);

        // RabbitMQ services
        services.AddMessagingServices();

        // Handlers
        services.AddScoped<FileDeliveryPreparedEventHandler>();

        // Health checks
        services.AddHealthChecks()
            .AddNpgSql(sp =>
            {
                var dbOptions = sp.GetRequiredService<IOptions<DatabaseOptions>>().Value;
                return dbOptions.NotificationDbContext;
            }, name: "database");

        return services;
    }

    private static void AddConfigurationOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<Configuration.RabbitMQOptions>()
            .Bind(configuration.GetSection(Configuration.RabbitMQOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<ServiceBusOptions>()
            .Bind(configuration.GetSection(ServiceBusOptions.SectionName))
            .ValidateOnStart();

        services.AddOptions<EmailOptions>()
            .Bind(configuration.GetSection(EmailOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Register IEmailDeliverySettings for Application layer access
        services.AddSingleton<IEmailDeliverySettings>(sp =>
            sp.GetRequiredService<IOptions<EmailOptions>>().Value);

        // SmtpOptions only validated if email mode is smtp
        services.AddOptions<SmtpOptions>()
            .Bind(configuration.GetSection(SmtpOptions.SectionName));
    }

    private static void AddDatabase(this IServiceCollection services)
    {
        services.AddDbContext<NotificationDbContext>((sp, options) =>
        {
            var dbOptions = sp.GetRequiredService<IOptions<DatabaseOptions>>().Value;

            options.UseNpgsql(dbOptions.NotificationDbContext, npgsqlOptions =>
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
    }

    private static void AddEmailService(this IServiceCollection services, IConfiguration configuration)
    {
        // Register RazorLight template renderer (works without MVC infrastructure)
        services.AddSingleton<IEmailTemplateRenderer, RazorEmailTemplateRenderer>();

        var emailOptions = configuration.GetSection(EmailOptions.SectionName).Get<EmailOptions>();
        var emailMode = emailOptions?.Mode ?? "console";

        if (emailMode.Equals("smtp", StringComparison.OrdinalIgnoreCase))
        {
            // Validate SmtpOptions when using SMTP mode
            services.AddOptions<SmtpOptions>()
                .Bind(configuration.GetSection(SmtpOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddScoped<IEmailService, SmtpEmailService>();
        }
        else
        {
            // Default to console for development
            services.AddScoped<IEmailService, ConsoleEmailService>();
        }
    }

    private static void AddMessagingServices(this IServiceCollection services)
    {
        // Register both background consumers - they check their configuration internally
        services.AddHostedService<FileDeliveryPreparedEventConsumer>();
        services.AddHostedService<ServiceBusFileDeliveryPreparedEventConsumer>();
    }
}
