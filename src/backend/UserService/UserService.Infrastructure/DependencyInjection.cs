using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using OpenIddict.Abstractions;

using UserService.Application.Common.Models.Email;
using UserService.Application.Events.Handlers;
using UserService.Application.Interfaces;
using UserService.Domain.Entities;
using UserService.Domain.Enums;
using UserService.Domain.Interfaces;
using UserService.Domain.Interfaces.Repositories;
using UserService.Infrastructure.Configuration;
using UserService.Infrastructure.Data;
using UserService.Infrastructure.Email.Services;
using UserService.Infrastructure.Messaging.Configuration;
using UserService.Infrastructure.Messaging.Publishers;
using UserService.Infrastructure.OpenIddict;
using UserService.Infrastructure.Persistence;
using UserService.Infrastructure.Persistence.Repositories;
using UserService.Infrastructure.Services;

namespace UserService.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            // Create logger for infrastructure registration
            using var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
            _logger = loggerFactory.CreateLogger("UserService.Infrastructure");

            // Register and validate all Options with fail-fast startup validation
            services.AddConfigurationOptions(configuration);

            // Core Infrastructure
            services.AddDatabase(configuration);
            services.AddIdentitySystem(configuration);
            services.AddCaching(configuration);

            // External Services
            services.AddEmailServices(configuration);
            services.AddHttpClients(configuration);

            // Domain Services
            services.AddRepositories();
            services.AddDomainServices();
            services.AddEventHandlers(configuration);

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

            // Seed data credentials
            services.AddOptions<SeedOptions>()
                .Bind(configuration.GetSection(SeedOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            // OpenIddict client secret
            services.AddOptions<OpenIddictOptions>()
                .Bind(configuration.GetSection(OpenIddictOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            // Redis connection
            services.AddOptions<RedisOptions>()
                .Bind(configuration.GetSection(RedisOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            // Email SMTP credentials
            services.AddOptions<EmailSettings>()
                .Bind(configuration.GetSection(EmailSettings.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            // Email frontend URLs (non-secret)
            services.AddOptions<EmailFrontendOptions>()
                .Bind(configuration.GetSection("FrontendEndpoint"))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            // RabbitMQ credentials (optional, for backwards compatibility)
            services.AddOptions<RabbitMQOptions>()
                .Bind(configuration.GetSection(RabbitMQOptions.SectionName));

            // Azure Service Bus (preferred messaging)
            services.AddOptions<ServiceBusOptions>()
                .Bind(configuration.GetSection(ServiceBusOptions.SectionName));

            // MassTransit messaging configuration
            services.AddOptions<MessagingOptions>()
                .Bind(configuration.GetSection(MessagingOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            // FileStorageService credentials
            services.AddOptions<FileStorageServiceOptions>()
                .Bind(configuration.GetSection(FileStorageServiceOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            return services;
        }

        #endregion Configuration Options

        #region Core Infrastructure

        private static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<UserDbContext>((serviceProvider, options) =>
            {
                var dbOptions = serviceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<DatabaseOptions>>();
                options.UseNpgsql(dbOptions.Value.UserDbContext)
                    .EnableDetailedErrors()
                    .EnableSensitiveDataLogging();

                // OpenIddict integration
                // options.UseOpenIddict();
            });

            // Register DatabaseSeeder
            services.AddScoped<DatabaseSeeder>();

            return services;
        }

        private static IServiceCollection AddIdentitySystem(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
            {
                // Password Requirements
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequiredLength = 6;

                // User Requirements
                options.User.RequireUniqueEmail = true;

                // OpenIddict claim mappings
                options.ClaimsIdentity.UserNameClaimType = OpenIddictConstants.Claims.Name;
                options.ClaimsIdentity.UserIdClaimType = OpenIddictConstants.Claims.Subject;
                options.ClaimsIdentity.RoleClaimType = OpenIddictConstants.Claims.Role;
                options.ClaimsIdentity.EmailClaimType = OpenIddictConstants.Claims.Email;
            })
            .AddEntityFrameworkStores<UserDbContext>()
            .AddDefaultTokenProviders();

            // Add OpenIddict OAuth2 Server
            services.AddOpenIddictConfiguration(configuration);

            return services;
        }

        private static IServiceCollection AddCaching(this IServiceCollection services, IConfiguration configuration)
        {
            var redisOptions = configuration.GetSection(RedisOptions.SectionName).Get<RedisOptions>();
            var connectionString = redisOptions?.ConnectionString;
            
            // If no Redis connection string configured, use in-memory cache
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                services.AddDistributedMemoryCache();
                return services;
            }
            
            // Try to configure Redis, but fall back to in-memory if connection fails
            try
            {
                services.AddStackExchangeRedisCache(options =>
                {
                    options.Configuration = connectionString;
                    options.InstanceName = "LeadSheetECommerce_";
                    // Configure connection to be more resilient
                    options.ConfigurationOptions = StackExchange.Redis.ConfigurationOptions.Parse(connectionString);
                    options.ConfigurationOptions.ConnectTimeout = 5000;
                    options.ConfigurationOptions.SyncTimeout = 5000;
                    options.ConfigurationOptions.AbortOnConnectFail = false;
                });
            }
            catch
            {
                // Fall back to in-memory cache if Redis configuration fails
                services.AddDistributedMemoryCache();
            }

            return services;
        }

        #endregion Core Infrastructure

        #region External Services

        private static IServiceCollection AddEmailServices(this IServiceCollection services, IConfiguration configuration)
        {
            // Email Services
            services.AddSingleton<IEmailTemplateRenderer, EmailTemplateRenderer>();
            
            // Check if SMTP is configured
            var emailSettings = configuration.GetSection(EmailSettings.SectionName).Get<EmailSettings>();
            var smtpConfigured = !string.IsNullOrWhiteSpace(emailSettings?.SmtpHost);
            
            if (smtpConfigured)
            {
                services.AddSingleton<IEmailService, EmailService>();
                _logger?.LogInformation("Using real EmailService with SMTP host: {SmtpHost}", emailSettings!.SmtpHost);
            }
            else
            {
                services.AddSingleton<IEmailService, MockEmailService>();
                _logger?.LogWarning("SMTP not configured - using MockEmailService (emails will be logged only)");
            }

            // Uncomment for Polly retry policy
            // services.Decorate<IEmailService, PollyEmailService>();

            return services;
        }

        private static IServiceCollection AddHttpClients(this IServiceCollection services, IConfiguration configuration)
        {
            // FileStorageService HttpClient
            services.AddHttpClient("FileStorageService", (serviceProvider, client) =>
            {
                var options = serviceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<FileStorageServiceOptions>>();

                client.BaseAddress = new Uri(options.Value.BaseUrl);
                client.DefaultRequestHeaders.Add("X-Service-Token", options.Value.ServiceToken);
                client.DefaultRequestHeaders.Add("User-Agent", "UserService/1.0");
            });

            return services;
        }

        #endregion External Services

        #region Domain Services

        private static IServiceCollection AddRepositories(this IServiceCollection services)
        {
            // Unit of Work Pattern
            services.AddScoped<IUnitOfWork, UnitOfWork>();

            // Generic Base Repository
            services.AddScoped(typeof(IBaseRepository<>), typeof(BaseRepository<>));

            // Specific Domain Repositories
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IUserProfileRepository, UserProfileRepository>();
            services.AddScoped<IRoleRepository, RoleRepository>();
            services.AddScoped<IPermissionRepository, PermissionRepository>();
            services.AddScoped<IUserPreferenceRepository, UserPreferenceRepository>();
            services.AddScoped<IUserAddressRepository, UserAddressRepository>();
            services.AddScoped<IUserConsentRepository, UserConsentRepository>();
            services.AddScoped<IAuditLogRepository, AuditLogRepository>();

            return services;
        }

        private static IServiceCollection AddDomainServices(this IServiceCollection services)
        {
            // System Services
            services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

            return services;
        }

        private static IServiceCollection AddEventHandlers(this IServiceCollection services, IConfiguration configuration)
        {
            // MassTransit messaging (supports both RabbitMQ and Azure Service Bus)
            services.AddMassTransitMessaging(configuration, _logger);
            services.AddScoped<IMessagePublisher, MassTransitMessagePublisher>();
            _logger?.LogInformation("Using MassTransit for message publishing and consuming");

            // Register event handlers (used by MassTransit consumers)
            services.AddScoped<FileUploadedIntegrationEventHandler>();
            services.AddScoped<UserEmailConfirmationRequestedEventHandler>();

            return services;
        }

        private static ILogger? _logger;

        #endregion Domain Services
    }
}