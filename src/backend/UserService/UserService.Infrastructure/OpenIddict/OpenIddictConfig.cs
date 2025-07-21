// Ignore Spelling: Iddict

using System.Security.Cryptography.X509Certificates;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using OpenIddict.Abstractions;
using OpenIddict.EntityFrameworkCore.Models;

using UserService.Infrastructure.Persistence;

namespace UserService.Infrastructure.OpenIddict
{
    public static class OpenIddictConfig
    {
        public static IServiceCollection AddOpenIddictConfiguration(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddOpenIddict()
                .AddCore(options =>
                {
                    options.UseEntityFrameworkCore()
                        .UseDbContext<UserDbContext>()
                        .ReplaceDefaultEntities<
                            OpenIddictEntityFrameworkCoreApplication<Guid>, // Specify Guid for Application
                            OpenIddictEntityFrameworkCoreAuthorization<Guid>, // Specify Guid for Authorization
                            OpenIddictEntityFrameworkCoreScope<Guid>,       // Specify Guid for Scope
                            OpenIddictEntityFrameworkCoreToken<Guid>,       // Specify Guid for Token
                            Guid>();
                })
                .AddServer(options =>
                {
                    options.SetTokenEndpointUris("/connect/token")
                        .SetAuthorizationEndpointUris("/connect/authorize")
                        .SetUserInfoEndpointUris("/connect/userinfo")
                        .SetIntrospectionEndpointUris("/connect/introspect")
                        .SetEndSessionEndpointUris("/connect/logout");

                    options.AllowPasswordFlow()
                        .AllowRefreshTokenFlow()
                        .AllowAuthorizationCodeFlow()
                        .AllowClientCredentialsFlow()
                        .RequireProofKeyForCodeExchange();

                    options.RegisterScopes(
                        OpenIddictConstants.Scopes.Email,
                        OpenIddictConstants.Scopes.Profile,
                        OpenIddictConstants.Scopes.Roles,
                        "userservice_api",
                        "files_api");

                    if (Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Development")
                    {
                        options.AddDevelopmentEncryptionCertificate()
                            .AddDevelopmentSigningCertificate();
                    }
                    else
                    {
                        options.AddEncryptionCertificate(GetCertificate(configuration["Certificates:Encryption"]!));
                        options.AddSigningCertificate(GetCertificate(configuration["Certificates:Signing"]!));
                    }

                    options.UseAspNetCore()
                        .EnableTokenEndpointPassthrough()
                        .EnableAuthorizationEndpointPassthrough()
                        .EnableUserInfoEndpointPassthrough()
                        .EnableStatusCodePagesIntegration()
                        .EnableEndSessionEndpointPassthrough();
                })
                .AddValidation(options =>
                {
                    options.UseLocalServer();
                    options.UseAspNetCore();
                });

            return services;
        }

        private static X509Certificate2 GetCertificate(string thumbprint)
        {
            using var store = new X509Store(StoreName.My, StoreLocation.LocalMachine);
            store.Open(OpenFlags.ReadOnly);
            var certs = store.Certificates.Find(X509FindType.FindByThumbprint, thumbprint, false);
            return certs.Count > 0 ? certs[0] : throw new InvalidOperationException("Certificate not found.");
        }
    }
}