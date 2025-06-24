using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using UserService.Application.Common.Models.Email;
using UserService.Application.Interfaces;
using UserService.Domain.Entities;
using UserService.Infrastructure.Data;
using UserService.Infrastructure.Email.Services;
using UserService.Infrastructure.OpenIddict;
using UserService.Infrastructure.Persistence;
using UserService.Infrastructure.Services;

namespace UserService.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<UserDbContext>(options =>
            {
                options.UseNpgsql(configuration.GetConnectionString("UserDbContext"));

                // OpenIddict integration
                options.UseOpenIddict();
            });

            services.AddIdentity<ApplicationUser, UserRole>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequiredLength = 6;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<UserDbContext>()
            .AddDefaultTokenProviders();

            // Add OpenIddict
            services.AddOpenIddictConfiguration(configuration);

            // Add external authentication
            //services.AddAuthentication()
            //    .AddGoogle(options =>
            //    {
            //        options.ClientId = configuration["Authentication:Google:ClientId"]!;
            //        options.ClientSecret = configuration["Authentication:Google:ClientSecret"]!;
            //    });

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
            services.Configure<EmailFrontendOptions>(configuration.GetSection("Frontend"));

            services.AddSingleton<IEmailTemplateRenderer, EmailTemplateRenderer>();
            services.AddSingleton<IEmailService, EmailService>();
            services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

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