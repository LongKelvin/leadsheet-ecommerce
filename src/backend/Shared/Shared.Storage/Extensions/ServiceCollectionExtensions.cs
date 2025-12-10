using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shared.Storage.Abstractions;
using Shared.Storage.Configuration;
using Shared.Storage.Providers;

namespace Shared.Storage.Extensions;

/// <summary>
/// Extension methods for registering object storage services in the dependency injection container.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds object storage services to the service collection based on configuration.
    /// Reads from "Storage:Provider" config key to determine which provider to use.
    /// Supported providers: "Minio", "AzureBlob"
    /// </summary>
    /// <param name="services">The service collection</param>
    /// <param name="config">The configuration</param>
    /// <returns>The service collection for chaining</returns>
    /// <exception cref="InvalidOperationException">Thrown when provider is not configured or unsupported</exception>
    public static IServiceCollection AddObjectStorage(this IServiceCollection services, IConfiguration config)
    {
        var provider = config["Storage:Provider"];

        if (string.IsNullOrWhiteSpace(provider))
        {
            throw new InvalidOperationException(
                "Storage provider not configured. Please set 'Storage:Provider' in configuration to 'Minio' or 'AzureBlob'.");
        }

        return provider.ToLowerInvariant() switch
        {
            "minio" => services.AddMinioStorage(config),
            "azureblob" or "azure" => services.AddAzureBlobStorage(config),
            _ => throw new InvalidOperationException(
                $"Unsupported storage provider '{provider}'. Supported providers: 'Minio', 'AzureBlob'.")
        };
    }

    /// <summary>
    /// Adds MinIO storage provider to the service collection.
    /// Reads configuration from "Storage:Minio" section.
    /// </summary>
    /// <param name="services">The service collection</param>
    /// <param name="config">The configuration</param>
    /// <returns>The service collection for chaining</returns>
    public static IServiceCollection AddMinioStorage(this IServiceCollection services, IConfiguration config)
    {
        // Read configuration using double-indirection pattern
        var minioSection = config.GetSection("Storage:Minio");
        
        var endpointKey = minioSection["Endpoint"];
        var accessKeyKey = minioSection["AccessKey"];
        var secretKeyKey = minioSection["SecretKey"];
        var useSslKey = minioSection["UseSsl"];
        var regionKey = minioSection["Region"];

        if (string.IsNullOrWhiteSpace(endpointKey))
        {
            throw new InvalidOperationException("Storage:Minio:Endpoint configuration key is required.");
        }

        if (string.IsNullOrWhiteSpace(accessKeyKey))
        {
            throw new InvalidOperationException("Storage:Minio:AccessKey configuration key is required.");
        }

        if (string.IsNullOrWhiteSpace(secretKeyKey))
        {
            throw new InvalidOperationException("Storage:Minio:SecretKey configuration key is required.");
        }

        // Get actual values from environment variables
        var endpoint = Environment.GetEnvironmentVariable(endpointKey);
        var accessKey = Environment.GetEnvironmentVariable(accessKeyKey);
        var secretKey = Environment.GetEnvironmentVariable(secretKeyKey);
        var useSslValue = Environment.GetEnvironmentVariable(useSslKey ?? "");
        var region = !string.IsNullOrWhiteSpace(regionKey) ? Environment.GetEnvironmentVariable(regionKey) : null;

        if (string.IsNullOrWhiteSpace(endpoint))
        {
            throw new InvalidOperationException($"Environment variable '{endpointKey}' is not set or is empty.");
        }

        if (string.IsNullOrWhiteSpace(accessKey))
        {
            throw new InvalidOperationException($"Environment variable '{accessKeyKey}' is not set or is empty.");
        }

        if (string.IsNullOrWhiteSpace(secretKey))
        {
            throw new InvalidOperationException($"Environment variable '{secretKeyKey}' is not set or is empty.");
        }

        // Parse UseSsl (default to true)
        var useSsl = string.IsNullOrWhiteSpace(useSslValue) || 
                     bool.Parse(useSslValue);

        var options = new MinioOptions
        {
            Endpoint = endpoint,
            AccessKey = accessKey,
            SecretKey = secretKey,
            UseSsl = useSsl,
            Region = region
        };

        options.Validate();

        services.AddSingleton<IObjectStorage>(sp =>
        {
            var logger = sp.GetService<ILogger<MinioObjectStorage>>();
            return new MinioObjectStorage(options, logger);
        });

        return services;
    }

    /// <summary>
    /// Adds Azure Blob Storage provider to the service collection.
    /// Reads configuration from "Storage:Azure" section.
    /// </summary>
    /// <param name="services">The service collection</param>
    /// <param name="config">The configuration</param>
    /// <returns>The service collection for chaining</returns>
    public static IServiceCollection AddAzureBlobStorage(this IServiceCollection services, IConfiguration config)
    {
        // Read configuration using double-indirection pattern
        var azureSection = config.GetSection("Storage:Azure");
        
        var connectionStringKey = azureSection["ConnectionString"];

        if (string.IsNullOrWhiteSpace(connectionStringKey))
        {
            throw new InvalidOperationException("Storage:Azure:ConnectionString configuration key is required.");
        }

        // Get actual value from environment variable
        var connectionString = Environment.GetEnvironmentVariable(connectionStringKey);

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException($"Environment variable '{connectionStringKey}' is not set or is empty.");
        }

        var options = new AzureBlobOptions
        {
            ConnectionString = connectionString
        };

        options.Validate();

        services.AddSingleton<IObjectStorage>(sp =>
        {
            var logger = sp.GetService<ILogger<AzureBlobStorage>>();
            return new AzureBlobStorage(options, logger);
        });

        return services;
    }

    /// <summary>
    /// Adds MinIO storage provider with explicit options.
    /// </summary>
    /// <param name="services">The service collection</param>
    /// <param name="options">MinIO configuration options</param>
    /// <returns>The service collection for chaining</returns>
    public static IServiceCollection AddMinioStorage(this IServiceCollection services, MinioOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();

        services.AddSingleton<IObjectStorage>(sp =>
        {
            var logger = sp.GetService<ILogger<MinioObjectStorage>>();
            return new MinioObjectStorage(options, logger);
        });

        return services;
    }

    /// <summary>
    /// Adds Azure Blob Storage provider with explicit options.
    /// </summary>
    /// <param name="services">The service collection</param>
    /// <param name="options">Azure Blob configuration options</param>
    /// <returns>The service collection for chaining</returns>
    public static IServiceCollection AddAzureBlobStorage(this IServiceCollection services, AzureBlobOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();

        services.AddSingleton<IObjectStorage>(sp =>
        {
            var logger = sp.GetService<ILogger<AzureBlobStorage>>();
            return new AzureBlobStorage(options, logger);
        });

        return services;
    }

    /// <summary>
    /// Adds a custom object storage implementation.
    /// </summary>
    /// <typeparam name="TImplementation">The implementation type</typeparam>
    /// <param name="services">The service collection</param>
    /// <returns>The service collection for chaining</returns>
    public static IServiceCollection AddObjectStorage<TImplementation>(this IServiceCollection services)
        where TImplementation : class, IObjectStorage
    {
        services.AddSingleton<IObjectStorage, TImplementation>();
        return services;
    }
}
