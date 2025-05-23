using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using UserService.Domain.Entities;
using UserService.Infrastructure.Data;
using UserService.Infrastructure.Persistence;

namespace UserService.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
        {
            services.AddDbContext<UserDbContext>(options =>
            {
                options.UseNpgsql(config.GetConnectionString("UserDbContext"));

                // OpenIddict integration
                options.UseOpenIddict();
            });

            services.AddIdentity<User, Role>()
                .AddEntityFrameworkStores<UserDbContext>()
                .AddDefaultTokenProviders();

            services.AddOpenIddict()
                .AddCore(opt =>
                {
                    opt.UseEntityFrameworkCore()
                        .UseDbContext<UserDbContext>()
                        .ReplaceDefaultEntities<Guid>();
                })
                .AddServer(opt =>
                {
                    opt.SetTokenEndpointUris("/connect/token");
                    opt.SetAuthorizationEndpointUris("/connect/authorize");

                    opt.AllowPasswordFlow()
                       .AllowClientCredentialsFlow()
                       .AllowRefreshTokenFlow();

                    opt.AcceptAnonymousClients();

                    opt.AddDevelopmentEncryptionCertificate();
                    opt.AddDevelopmentSigningCertificate();

                    opt.UseAspNetCore()
                        .EnableTokenEndpointPassthrough()
                        .EnableAuthorizationEndpointPassthrough();

                    opt.DisableAccessTokenEncryption(); // Optional
                })
                .AddValidation(opt =>
                {
                    opt.UseLocalServer();
                    opt.UseAspNetCore();
                });


            // Register DatabaseSeeder
            services.AddScoped<DatabaseSeeder>();

            return services;
        }
    }

}
