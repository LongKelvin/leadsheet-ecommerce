using FluentValidation;

using MediatR;

using Microsoft.Extensions.DependencyInjection;

using SheetImageProcessingService.Application.Behaviors;
using SheetImageProcessingService.Application.Features.ProcessSheetImage;

namespace SheetImageProcessingService.Application;

/// <summary>
/// Extension methods for configuring application services.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds application layer services to the service collection.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // MediatR
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssemblyContaining<ProcessSheetImageCommand>());

        // Register all validators in the assembly
        services.AddValidatorsFromAssemblyContaining<ProcessSheetImageCommandValidator>();

        // FluentValidation
        services.AddValidatorsFromAssemblyContaining<ProcessSheetImageCommandValidator>();

        // MediatR pipeline (CQRS)
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));


        return services;
    }
}
