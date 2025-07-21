using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using OpenIddict.Abstractions;

namespace UserService.Infrastructure.OpenIddict;

public static class ApplicationDescriptor
{
    public static async Task SeedClientsAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var applicationManager = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();
        var scopeManager = scope.ServiceProvider.GetRequiredService<IOpenIddictScopeManager>();

        // Register the userservice_api scope
        if (await scopeManager.FindByNameAsync("userservice_api") == null)
        {
            await scopeManager.CreateAsync(new OpenIddictScopeDescriptor
            {
                Name = "userservice_api",
                DisplayName = "User Service API Scope",
                Resources = { "resource_server" }
            });
        }

        // Register the files_api scope for FileStorageService
        if (await scopeManager.FindByNameAsync("files_api") == null)
        {
            await scopeManager.CreateAsync(new OpenIddictScopeDescriptor
            {
                Name = "files_api",
                DisplayName = "File Storage Service API Scope",
                Resources = { "resource_server" }
            });
        }

        var clientId = configuration["OpenIddict:ClientId"] ?? "lead-sheet-client";
        var clientSecret = configuration["OpenIddict:ClientSecret"];
        var displayName = configuration["OpenIddict:DisplayName"] ?? "Lead Sheet Client";
        var redirectUri = configuration["OpenIddict:RedirectUri"];

        if (string.IsNullOrEmpty(clientSecret))
        {
            throw new InvalidOperationException("Client secret is missing in configuration.");
        }

        // Delete existing client to ensure updated permissions
        var existingClient = await applicationManager.FindByClientIdAsync(clientId);
        if (existingClient != null)
        {
            await applicationManager.DeleteAsync(existingClient);
        }

        // Create client with updated permissions
        await applicationManager.CreateAsync(new OpenIddictApplicationDescriptor
        {
            ClientId = clientId,
            ClientSecret = clientSecret,
            ClientType = OpenIddictConstants.ClientTypes.Confidential,
            DisplayName = displayName,
            RedirectUris = { new Uri(redirectUri!) },
            Permissions =
            {
                OpenIddictConstants.Permissions.Endpoints.Token,
                OpenIddictConstants.Permissions.Endpoints.Authorization,
                OpenIddictConstants.Permissions.GrantTypes.AuthorizationCode,
                OpenIddictConstants.Permissions.GrantTypes.Password,
                OpenIddictConstants.Permissions.GrantTypes.RefreshToken,
                OpenIddictConstants.Permissions.ResponseTypes.Code,
                OpenIddictConstants.Permissions.Scopes.Email,
                OpenIddictConstants.Permissions.Scopes.Profile,
                OpenIddictConstants.Permissions.Scopes.Roles,
                OpenIddictConstants.Permissions.Prefixes.Scope + "userservice_api",
                OpenIddictConstants.Permissions.Prefixes.Scope + "files_api"
            },
            Requirements =
            {
                OpenIddictConstants.Requirements.Features.ProofKeyForCodeExchange
            }
        });

        // Register FileStorageService as a client for service-to-service communication
        const string fileServiceClientId = "filestorageservice-client";
        var existingFileServiceClient = await applicationManager.FindByClientIdAsync(fileServiceClientId);
        if (existingFileServiceClient != null)
        {
            await applicationManager.DeleteAsync(existingFileServiceClient);
        }

        await applicationManager.CreateAsync(new OpenIddictApplicationDescriptor
        {
            ClientId = fileServiceClientId,
            ClientSecret = "filestorageservice-secret", // In production, use secure secrets
            ClientType = OpenIddictConstants.ClientTypes.Confidential,
            DisplayName = "File Storage Service",
            Permissions =
            {
                OpenIddictConstants.Permissions.Endpoints.Token,
                OpenIddictConstants.Permissions.GrantTypes.ClientCredentials,
                OpenIddictConstants.Permissions.Prefixes.Scope + "userservice_api",
                OpenIddictConstants.Permissions.Prefixes.Scope + "files_api"
            }
        });
    }
}