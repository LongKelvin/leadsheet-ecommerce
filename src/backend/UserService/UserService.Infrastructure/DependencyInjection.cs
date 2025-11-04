using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using OpenIddict.Abstractions;

using UserService.Application.Common.Models.Email;
using UserService.Application.Events.Handlers;
using UserService.Application.Interfaces;
using UserService.Domain.Entities;
using UserService.Domain.Enums;
using UserService.Domain.Interfaces;
using UserService.Domain.Interfaces.Repositories;
using UserService.Infrastructure.Data;
using UserService.Infrastructure.Email.Services;
using UserService.Infrastructure.Messaging;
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
            // Core Infrastructure
            services.AddDatabase(configuration);
            services.AddIdentitySystem(configuration);
            services.AddCaching(configuration);

            // External Services
            services.AddRabbitMQOptions(configuration);

            services.AddEmailServices(configuration);
            services.AddHttpClients(configuration);

            // Domain Services
            services.AddRepositories();
            services.AddDomainServices();
            services.AddEventHandlers();

            return services;
        }

        #region Core Infrastructure

        private static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<UserDbContext>(options =>
            {
                options.UseNpgsql(configuration.GetConnectionString("UserDbContext"))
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
            // Get Redis connection string with fallback for development
            var connectionStringKey = configuration["Redis:ConnectionString"];
            var redisConnectionString = configuration[connectionStringKey!];
            
            // Fallback to localhost Redis for development if Docker Redis is not available
            if (string.IsNullOrEmpty(redisConnectionString) || redisConnectionString.Contains("redis:6379"))
            {
                redisConnectionString = "localhost:6379";
            }
            
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnectionString;
                options.InstanceName = "LeadSheetECommerce_";
            });

            return services;
        }

        #endregion Core Infrastructure

        #region External Services

        private static IServiceCollection AddEmailServices(this IServiceCollection services, IConfiguration configuration)
        {
            // Configuration Options
            services.Configure<EmailSettings>(configuration.GetSection("EmailSettings"));
            services.Configure<EmailFrontendOptions>(configuration.GetSection("FrontendEndpoint"));

            // Email Services
            services.AddSingleton<IEmailTemplateRenderer, EmailTemplateRenderer>();
            services.AddSingleton<IEmailService, EmailService>();

            // Uncomment for Polly retry policy
            // services.Decorate<IEmailService, PollyEmailService>();

            return services;
        }

        private static IServiceCollection AddHttpClients(this IServiceCollection services, IConfiguration configuration)
        {
            // FileStorageService HttpClient
            services.AddHttpClient("FileStorageService", (serviceProvider, client) =>
            {
                var config = serviceProvider.GetRequiredService<IConfiguration>();

                // Use double-indirection pattern
                var baseUrlKey = config["FileStorageService:BaseUrl"];
                var serviceTokenKey = config["FileStorageService:ServiceToken"];

                var baseUrl = config[baseUrlKey!]!;
                var serviceToken = config[serviceTokenKey!];

                client.BaseAddress = new Uri(baseUrl);
                client.DefaultRequestHeaders.Add("User-Agent", "UserService/1.0");

                if (!string.IsNullOrEmpty(serviceToken))
                {
                    client.DefaultRequestHeaders.Add("Authorization", $"Bearer {serviceToken}");
                }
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

        private static IServiceCollection AddEventHandlers(this IServiceCollection services)
        {
            // Register messaging services
            services.AddSingleton<IMessagePublisher, RabbitMQMessagePublisher>();

            // Register event handlers
            services.AddScoped<FileUploadedIntegrationEventHandler>();
            services.AddScoped<UserEmailConfirmationRequestedEventHandler>();

            // Register background services with proper DI
            services.AddHostedService<FileUploadedEventConsumer>();
            services.AddHostedService<EmailConfirmationEventConsumer>();

            return services;
        }

        #endregion Domain Services

        #region Messaging Configuration

        public static IServiceCollection AddRabbitMQOptions(this IServiceCollection services, IConfiguration configuration)
        {
            // Register using IOptions pattern for consistency
            services.Configure<RabbitMQOptions>(options =>
            {
                var rabbitMqOptions = CreateRabbitMqOptions(configuration);
                options.HostName = rabbitMqOptions.HostName;
                options.Port = rabbitMqOptions.Port;
                options.UserName = rabbitMqOptions.UserName;
                options.Password = rabbitMqOptions.Password;
                options.ExchangeName = rabbitMqOptions.ExchangeName;
                options.VirtualHost = rabbitMqOptions.VirtualHost;
            });
            
            // Also register as singleton for direct injection (backwards compatibility)
            var rabbitMqOptions = CreateRabbitMqOptions(configuration);
            services.AddSingleton(rabbitMqOptions);
            
            return services;
        }

        private static RabbitMQOptions CreateRabbitMqOptions(IConfiguration config)
        {
            var rabbitSection = config.GetSection("RabbitMq");

            // Follow double-indirection pattern
            var envHostKey = rabbitSection["Host"];
            var envPortKey = rabbitSection["Port"];
            var envUserKey = rabbitSection["User"];
            var envPassKey = rabbitSection["Pass"];
            var exchangeName = rabbitSection["Exchange"];

            // Debug: Log the keys and resolved values
            Console.WriteLine($"RabbitMQ Config Debug:");
            Console.WriteLine($"  Host Key: '{envHostKey}' -> Value: '{config[envHostKey!]}'");
            Console.WriteLine($"  Port Key: '{envPortKey}' -> Value: '{config[envPortKey!]}'");
            Console.WriteLine($"  User Key: '{envUserKey}' -> Value: '{config[envUserKey!]}'");
            Console.WriteLine($"  Pass Key: '{envPassKey}' -> Value: '{(string.IsNullOrEmpty(config[envPassKey!]) ? "[EMPTY]" : "[SET]")}'");
            Console.WriteLine($"  Exchange: '{exchangeName}'");

            return new RabbitMQOptions
            {
                HostName = config[envHostKey!] ?? "localhost",
                Port = int.TryParse(config[envPortKey!], out var port) ? port : 5672,
                UserName = config[envUserKey!] ?? "guest",
                Password = config[envPassKey!] ?? "guest",
                ExchangeName = exchangeName ?? "default.exchange"
            };
        }

        #endregion Messaging Configuration

        #region Optional: Polly Decorator Pattern (commented out)

        // Uncomment this class if you want to add retry policies to email service
        /*
        public class PollyEmailService : IEmailService
        {
            private readonly IEmailService _inner;
            private readonly IAsyncPolicy _retryPolicy;

            public PollyEmailService(IEmailService inner)
            {
                _inner = inner;
                _retryPolicy = Policy
                    .Handle<Exception>()
                    .WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));
            }

            public async Task SendEmailAsync(string to, string subject, string body)
            {
                await _retryPolicy.ExecuteAsync(() => _inner.SendEmailAsync(to, subject, body));
            }

            public async Task SendVerificationEmailAsync(string to, string displayName, string verificationLink)
            {
                await _retryPolicy.ExecuteAsync(() => _inner.SendVerificationEmailAsync(to, displayName, verificationLink));
            }
        }
        */

        #endregion Optional: Polly Decorator Pattern (commented out)
    }
}