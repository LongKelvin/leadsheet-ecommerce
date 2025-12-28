using FileStorageService.Application.Common.Models;
using FileStorageService.Application.Interfaces;

using MediatR;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FileStorageService.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
        {
            // Register ServiceUrlsOptions for Application layer handlers
            services.AddOptions<ServiceUrlsOptions>()
                .Bind(configuration.GetSection(ServiceUrlsOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            // Register MediatR for CQRS pattern
            services.AddMediatR(cfg => { cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly); });

            // Register mock implementations for external services
            services.AddScoped<IUserServiceClient, MockUserServiceClient>();
            services.AddScoped<ILeadSheetServiceClient, MockLeadSheetServiceClient>();

            return services;
        }
    }

    // Mock implementations for external services
    internal class MockUserServiceClient : IUserServiceClient
    {
        public async Task<bool> ValidateUserAsync(string userId, string jwtToken)
        {
            // Mock implementation - always returns true for now
            await Task.Delay(10);
            return true;
        }
    }

    internal class MockLeadSheetServiceClient : ILeadSheetServiceClient
    {
        // Mock implementation - empty for now
    }
}
