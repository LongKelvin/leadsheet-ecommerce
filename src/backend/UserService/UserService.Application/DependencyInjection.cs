using Microsoft.Extensions.DependencyInjection;

using UserService.Application.Services.Interfaces;

namespace UserService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        // Register your services here
        services.AddScoped<IUserService, Services.UserService>();
        services.AddScoped<IHealthCheckService, Services.HealthCheckService>();

        return services;
    }
}
