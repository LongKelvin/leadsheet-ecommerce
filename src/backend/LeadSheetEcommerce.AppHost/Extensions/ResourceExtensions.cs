using Aspire.Hosting.ApplicationModel;

namespace LeadSheetEcommerce.AppHost.Extensions;

/// <summary>
/// Extension methods for configuring resources with health checks.
/// Follows .NET Aspire patterns for resource orchestration.
/// </summary>
public static class ResourceExtensions
{
    /// <summary>
    /// Adds health check configuration to a project resource.
    /// </summary>
    public static IResourceBuilder<ProjectResource> WithHealthChecks(
        this IResourceBuilder<ProjectResource> builder,
        string healthCheckPath = "/health")
    {
        return builder
            .WithEnvironment("HealthChecks__Enabled", "true")
            .WithEnvironment("HealthChecks__Path", healthCheckPath);
    }

    /// <summary>
    /// Configures a project to wait for multiple resources to be ready before starting.
    /// </summary>
    public static IResourceBuilder<ProjectResource> WaitForAll(
        this IResourceBuilder<ProjectResource> builder,
        params IResourceBuilder<IResource>[] dependencies)
    {
        foreach (var dependency in dependencies)
        {
            builder = builder.WaitFor(dependency);
        }
        return builder;
    }
}


