using FluentValidation;

using MediatR;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using UserService.Application.Behaviors;
using UserService.Application.Common.Models.ExternalAuth;
using UserService.Application.Services;

namespace UserService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Register your services here
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));

        // FluentValidation & Behaviors
        services.AddValidatorsFromAssembly(typeof(UserService.Application.AssemblyReference).Assembly, includeInternalTypes: true);
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        services.AddHttpContextAccessor();

        services.Configure<AuthenticationOptions>(
            configuration.GetSection("Authentication"));

        // Register application services
        services.AddHttpClient<IFileUrlResolver, FileUrlResolver>();
        services.AddScoped<IFileUrlResolver, FileUrlResolver>();

        return services;
    }
}