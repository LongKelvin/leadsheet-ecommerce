using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using UserService.Domain.Entities;
using UserService.Infrastructure.Data;
using UserService.Infrastructure.OpenIddict;
using UserService.Infrastructure.Persistence;
using UserService.Infrastructure.Services;
using UserService.Infrastructure.Services.Interfaces;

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

            services.AddIdentity<ApplicationUser, Role>(options =>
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

            // Register DatabaseSeeder
            services.AddScoped<DatabaseSeeder>();
            services.AddScoped<IEmailService,EmailService>();

            return services;
        }
    }
}