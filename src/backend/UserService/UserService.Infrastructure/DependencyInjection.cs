using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using OpenIddict.Abstractions;

using UserService.Application.Common.Models.Email;
using UserService.Application.Interfaces;
using UserService.Domain.Entities;
using UserService.Domain.Enums;
using UserService.Domain.Interfaces;
using UserService.Domain.Interfaces.Repositories;
using UserService.Infrastructure.Data;
using UserService.Infrastructure.Email.Services;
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
            services.AddDbContext<UserDbContext>(options =>
            {
                options.UseNpgsql(configuration.GetConnectionString("UserDbContext"))
                .EnableDetailedErrors()
                .EnableSensitiveDataLogging();

                // OpenIddict integration
                // options.UseOpenIddict();
            });

            services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequiredLength = 6;
                options.User.RequireUniqueEmail = true;

                // OpenIddict claim mappings
                options.ClaimsIdentity.UserNameClaimType = OpenIddictConstants.Claims.Name;
                options.ClaimsIdentity.UserIdClaimType = OpenIddictConstants.Claims.Subject;
                options.ClaimsIdentity.RoleClaimType = OpenIddictConstants.Claims.Role;
                options.ClaimsIdentity.EmailClaimType = OpenIddictConstants.Claims.Email;
            })
            .AddEntityFrameworkStores<UserDbContext>()
            .AddDefaultTokenProviders();

            // Add OpenIddict
            services.AddOpenIddictConfiguration(configuration);

            // Add Redis for distributed cache
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = configuration["Redis:ConnectionString"];
                options.InstanceName = "LeadSheetECommerce_";
            });

            //services.AddScoped<IEmailService>(sp =>
            //{
            //    IEmailService? emailService = (IEmailService?)sp.GetRequiredService<EmailService>();
            //    return new PollyEmailService(emailService);
            //});
            //services.AddScoped<EmailService>();

            // Register DatabaseSeeder
            services.AddScoped<DatabaseSeeder>();

            // Register service DI
            services.Configure<EmailSettings>(configuration.GetSection("EmailSettings"));
            services.Configure<EmailFrontendOptions>(configuration.GetSection("FrontendEndpoint"));

            services.AddSingleton<IEmailTemplateRenderer, EmailTemplateRenderer>();
            services.AddSingleton<IEmailService, EmailService>();
            services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

            // Register the generic base repository
            services.AddScoped(typeof(IBaseRepository<>), typeof(BaseRepository<>));

            // Register specific repositories
            services.AddScoped<IUnitOfWork, UnitOfWork>();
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

        //public class PollyEmailService(IEmailService inner) : IEmailService
        //{
        //    private readonly IEmailService _inner = inner;
        //    private readonly IAsyncPolicy _retryPolicy = Policy
        //        .Handle<Exception>()
        //        .WaitAndRetryAsync(3, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));

        //    public async Task SendEmailAsync(string to, string subject, string body)
        //    {
        //        await _retryPolicy.ExecuteAsync(() => _inner.SendEmailAsync(to, subject, body));
        //    }

        //    public async Task SendVerificationEmailAsync(string to, string displayName, string verificationLink)
        //    {
        //        await _retryPolicy.ExecuteAsync(() => _inner.SendVerificationEmailAsync(to, displayName, verificationLink));
        //    }
        //}
    }
}