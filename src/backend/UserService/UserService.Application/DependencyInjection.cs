using FluentValidation;

using MediatR;

using Microsoft.Extensions.DependencyInjection;

using UserService.Application.Behaviors;

namespace UserService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        // Register your services here
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));

        // FluentValidation & Behaviors
        services.AddValidatorsFromAssembly(typeof(UserService.Application.AssemblyReference).Assembly, includeInternalTypes: true);
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        return services;
    }
}
