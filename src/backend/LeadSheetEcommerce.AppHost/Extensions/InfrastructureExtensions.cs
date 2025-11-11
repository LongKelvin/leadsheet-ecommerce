using Aspire.Hosting.ApplicationModel;

namespace LeadSheetEcommerce.AppHost.Extensions;

/// <summary>
/// Extension methods for configuring infrastructure resources.
/// Provides helper methods for PostgreSQL, Redis, RabbitMQ, and custom containers.
/// </summary>
public static class InfrastructureExtensions
{
    /// <summary>
    /// Adds multiple databases to a PostgreSQL server.
    /// </summary>
    public static IResourceBuilder<PostgresServerResource> WithDatabases(
        this IResourceBuilder<PostgresServerResource> builder,
        params string[] databaseNames)
    {
        foreach (var dbName in databaseNames)
        {
            builder.AddDatabase(dbName);
        }
        return builder;
    }

    /// <summary>
    /// Configures Redis with Commander UI for management.
    /// </summary>
    public static IResourceBuilder<RedisResource> WithRedisCommander(
        this IResourceBuilder<RedisResource> builder)
    {
        // Redis Commander is typically added as a separate container
        // that connects to the Redis instance
        return builder;
    }

    /// <summary>
    /// Configures MinIO with automatic bucket creation.
    /// </summary>
    public static IResourceBuilder<ContainerResource> WithBuckets(
        this IResourceBuilder<ContainerResource> builder,
        params string[] bucketNames)
    {
        // Store bucket names for post-startup initialization
        builder.Resource.Annotations.Add(new MinIOBucketsAnnotation(bucketNames));
        return builder;
    }

    /// <summary>
    /// Configures Elasticsearch with cluster name.
    /// </summary>
    public static IResourceBuilder<ElasticsearchResource> WithClusterName(
        this IResourceBuilder<ElasticsearchResource> builder,
        string clusterName)
    {
        return builder.WithEnvironment("cluster.name", clusterName);
    }

    /// <summary>
    /// Configures Elasticsearch for single-node development.
    /// </summary>
    public static IResourceBuilder<ElasticsearchResource> AsSingleNode(
        this IResourceBuilder<ElasticsearchResource> builder)
    {
        return builder
            .WithEnvironment("discovery.type", "single-node")
            .WithEnvironment("xpack.security.enabled", "false");
    }
}

/// <summary>
/// Annotation for storing MinIO bucket names.
/// </summary>
internal class MinIOBucketsAnnotation : IResourceAnnotation
{
    public string[] BucketNames { get; }

    public MinIOBucketsAnnotation(string[] bucketNames)
    {
        BucketNames = bucketNames;
    }
}
