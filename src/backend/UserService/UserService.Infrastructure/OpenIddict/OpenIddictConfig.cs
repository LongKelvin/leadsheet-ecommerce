// Ignore Spelling: Iddict

using System.Security.Cryptography;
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

                    // Cross-platform certificate configuration
                    var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
                    var isLinux = Environment.OSVersion.Platform == PlatformID.Unix;
                    var isDocker = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true";
                    
                    if (environment == "Development" || isLinux || isDocker)
                    {
                        // Use development certificates for:
                        // - Development environment
                        // - Linux/Unix systems (including Docker containers)
                        // - Any container environment
                        options.AddDevelopmentEncryptionCertificate()
                            .AddDevelopmentSigningCertificate();
                    }
                    else
                    {
                        // Production Windows environment - use certificate store
                        try
                        {
                            options.AddEncryptionCertificate(GetCertificate(configuration["Certificates:Encryption"]!));
                            options.AddSigningCertificate(GetCertificate(configuration["Certificates:Signing"]!));
                        }
                        catch (Exception ex) when (ex is CryptographicException || ex is InvalidOperationException)
                        {
                            // Fallback to development certificates if store access fails
                            options.AddDevelopmentEncryptionCertificate()
                                .AddDevelopmentSigningCertificate();
                        }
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
            if (string.IsNullOrWhiteSpace(thumbprint))
            {
                throw new InvalidOperationException("Certificate thumbprint cannot be null or empty.");
            }

            // Try different store locations based on the platform
            var storeLocations = new[] { StoreLocation.LocalMachine, StoreLocation.CurrentUser };
            var storeNames = new[] { StoreName.My, StoreName.Root };

            foreach (var location in storeLocations)
            {
                foreach (var storeName in storeNames)
                {
                    try
                    {
                        using var store = new X509Store(storeName, location);
                        store.Open(OpenFlags.ReadOnly);
                        var certs = store.Certificates.Find(X509FindType.FindByThumbprint, thumbprint, false);
                        
                        if (certs.Count > 0)
                        {
                            return certs[0];
                        }
                    }
                    catch (CryptographicException)
                    {
                        // Store not accessible on this platform/location combination, try next
                        continue;
                    }
                }
            }

            throw new InvalidOperationException($"Certificate with thumbprint '{thumbprint}' not found in any accessible certificate store.");
        }
    }
}