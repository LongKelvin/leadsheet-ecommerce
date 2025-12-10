# Shared.Storage

A unified, cloud-agnostic object storage SDK for the LeadSheet E-commerce platform. This SDK provides a consistent interface for working with multiple cloud storage providers including MinIO, Azure Blob Storage, AWS S3, and other S3-compatible services.

## Features

- ✅ **Unified Interface**: Single `IObjectStorage` interface for all providers
- ✅ **Multi-Provider Support**: MinIO (implemented), Azure Blob (placeholder), AWS S3 (future)
- ✅ **Presigned URLs**: Generate secure upload/download URLs for direct client access
- ✅ **Streaming**: Efficient stream-based upload/download operations
- ✅ **Metadata Support**: Attach custom metadata to objects
- ✅ **Thread-Safe**: All operations are async and thread-safe
- ✅ **Dependency Injection**: First-class DI support with configuration-based provider selection
- ✅ **Logging**: Comprehensive logging support via `ILogger`
- ✅ **.NET 9**: Built on .NET 9 with modern C# features

## Installation

This is an internal shared library. Reference it in your project:

```xml
<ProjectReference Include="..\..\..\Shared\Shared.Storage\Shared.Storage.csproj" />
```

## Configuration

### appsettings.json Configuration

The SDK follows the LeadSheet double-indirection pattern where `appsettings.json` contains environment variable **keys**, not values:

```json
{
  "Storage": {
    "Provider": "Minio",
    "Minio": {
      "Endpoint": "MINIO_ENDPOINT",
      "AccessKey": "MINIO_ACCESS_KEY",
      "SecretKey": "MINIO_SECRET_KEY",
      "UseSsl": "MINIO_USE_SSL"
    },
    "Azure": {
      "ConnectionString": "AZURE_STORAGE_CONNECTION_STRING"
    }
  }
}
```

### Environment Variables (.env)

Set actual values in environment variables:

```bash
# MinIO Configuration
MINIO_ENDPOINT=localhost:9000
MINIO_ACCESS_KEY=minioadmin
MINIO_SECRET_KEY=minioadmin
MINIO_USE_SSL=false

# Azure Blob Storage (when implemented)
AZURE_STORAGE_CONNECTION_STRING=DefaultEndpointsProtocol=https;AccountName=...
```

### Docker Configuration

```bash
# Docker environment
MINIO_ENDPOINT=minio:9000
MINIO_ACCESS_KEY=minioadmin
MINIO_SECRET_KEY=minioadmin
MINIO_USE_SSL=false
```

## Usage

### 1. Register in Startup/Program.cs

```csharp
using Shared.Storage.Extensions;

// Automatic provider selection based on configuration
builder.Services.AddObjectStorage(builder.Configuration);
```

### 2. Inject and Use

```csharp
using Shared.Storage.Abstractions;

public class FileService
{
    private readonly IObjectStorage _storage;
    private const string BucketName = "my-bucket";

    public FileService(IObjectStorage storage)
    {
        _storage = storage;
    }

    // Generate presigned URL for client upload
    public async Task<string> GetUploadUrlAsync(string fileName)
    {
        var key = $"uploads/{Guid.NewGuid()}/{fileName}";
        var expires = TimeSpan.FromMinutes(15);
        
        var url = await _storage.GetPresignedPutUrlAsync(
            BucketName, 
            key, 
            expires);
        
        return url;
    }

    // Upload file from server
    public async Task UploadFileAsync(string key, Stream fileStream, string contentType)
    {
        var metadata = new Dictionary<string, string>
        {
            ["uploaded-by"] = "file-service",
            ["timestamp"] = DateTime.UtcNow.ToString("O")
        };

        await _storage.UploadStreamAsync(
            BucketName,
            key,
            fileStream,
            contentType,
            metadata);
    }

    // Generate presigned URL for client download
    public async Task<string> GetDownloadUrlAsync(string key)
    {
        var expires = TimeSpan.FromHours(1);
        
        var url = await _storage.GetPresignedGetUrlAsync(
            BucketName, 
            key, 
            expires);
        
        return url;
    }

    // Download file to server
    public async Task<Stream> DownloadFileAsync(string key)
    {
        return await _storage.DownloadObjectAsync(BucketName, key);
    }

    // Check if file exists
    public async Task<bool> FileExistsAsync(string key)
    {
        return await _storage.ObjectExistsAsync(BucketName, key);
    }

    // Get file metadata
    public async Task<ObjectInfo> GetFileInfoAsync(string key)
    {
        var info = await _storage.GetObjectInfoAsync(BucketName, key);
        
        Console.WriteLine($"Size: {info.Size} bytes");
        Console.WriteLine($"Content-Type: {info.ContentType}");
        Console.WriteLine($"Last Modified: {info.LastModified}");
        Console.WriteLine($"ETag: {info.Etag}");
        
        return info;
    }

    // Delete file
    public async Task DeleteFileAsync(string key)
    {
        await _storage.DeleteObjectAsync(BucketName, key);
    }
}
```

## API Reference

### IObjectStorage Interface

```csharp
public interface IObjectStorage
{
    // Generate presigned PUT URL (client upload)
    Task<string> GetPresignedPutUrlAsync(
        string bucket, 
        string key, 
        TimeSpan expires, 
        IDictionary<string, string>? metadata = null, 
        CancellationToken ct = default);

    // Generate presigned GET URL (client download)
    Task<string> GetPresignedGetUrlAsync(
        string bucket, 
        string key, 
        TimeSpan expires, 
        CancellationToken ct = default);

    // Download object (server-side)
    Task<Stream> DownloadObjectAsync(
        string bucket, 
        string key, 
        CancellationToken ct = default);

    // Upload object (server-side)
    Task UploadStreamAsync(
        string bucket, 
        string key, 
        Stream data, 
        string contentType, 
        IDictionary<string, string>? metadata = null, 
        CancellationToken ct = default);

    // Get object metadata
    Task<ObjectInfo> GetObjectInfoAsync(
        string bucket, 
        string key, 
        CancellationToken ct = default);

    // Delete object
    Task DeleteObjectAsync(
        string bucket, 
        string key, 
        CancellationToken ct = default);

    // Check if object exists
    Task<bool> ObjectExistsAsync(
        string bucket, 
        string key, 
        CancellationToken ct = default);
}
```

### ObjectInfo Record

```csharp
public record ObjectInfo(
    string Etag,           // Version identifier
    long Size,             // Size in bytes
    DateTimeOffset LastModified,  // Last modification timestamp
    string ContentType     // MIME type
);
```

## Provider-Specific Notes

### MinIO / S3-Compatible

- ✅ Fully implemented
- ✅ All methods working
- ✅ Automatic bucket creation
- ✅ SSL/TLS support
- ⚠️ Metadata in presigned PUT URLs must be sent by client during actual PUT request

### Azure Blob Storage

- ⚠️ Placeholder implementation
- All methods throw `NotImplementedException`
- Ready for future implementation
- Configuration structure in place

### AWS S3

- 📝 Not yet implemented
- Can be easily added by implementing `IObjectStorage`
- Use AWS SDK for .NET

## Advanced Usage

### Manual Provider Registration

```csharp
using Shared.Storage.Configuration;
using Shared.Storage.Extensions;

// Register MinIO explicitly
var minioOptions = new MinioOptions
{
    Endpoint = "localhost:9000",
    AccessKey = "minioadmin",
    SecretKey = "minioadmin",
    UseSsl = false
};

builder.Services.AddMinioStorage(minioOptions);

// Or Azure Blob
var azureOptions = new AzureBlobOptions
{
    ConnectionString = "DefaultEndpointsProtocol=https;..."
};

builder.Services.AddAzureBlobStorage(azureOptions);
```

### Custom Provider Implementation

```csharp
using Shared.Storage.Abstractions;

public class CustomStorageProvider : IObjectStorage
{
    // Implement all interface methods
}

// Register custom provider
builder.Services.AddObjectStorage<CustomStorageProvider>();
```

## Error Handling

```csharp
using Shared.Storage.Exceptions;

try
{
    var info = await _storage.GetObjectInfoAsync("my-bucket", "file.txt");
}
catch (ObjectNotFoundException ex)
{
    // Object doesn't exist
    Console.WriteLine($"Not found: {ex.Message}");
}
catch (ArgumentException ex)
{
    // Invalid parameters
    Console.WriteLine($"Invalid arguments: {ex.Message}");
}
catch (Exception ex)
{
    // Other storage errors
    Console.WriteLine($"Storage error: {ex.Message}");
}
```

## Best Practices

1. **Bucket Naming**: Use consistent, lowercase bucket names
2. **Key Structure**: Use hierarchical paths like `users/{userId}/avatar/{fileId}.png`
3. **Presigned URLs**: Set reasonable expiration times (15 min for upload, 1-7 days for download)
4. **Metadata**: Use metadata for tracking, not sensitive information
5. **Streams**: Always dispose streams properly (use `using` statements)
6. **Cancellation Tokens**: Pass cancellation tokens for long operations
7. **Error Handling**: Always wrap storage operations in try-catch blocks

## Migration from Old FileStorageService

If you're migrating from the old MinIO-specific implementation:

**Old Pattern:**
```csharp
// Direct MinIO dependency
private readonly IMinioClient _minioClient;

await _minioClient.PutObjectAsync(new PutObjectArgs()...);
```

**New Pattern:**
```csharp
// Provider-agnostic interface
private readonly IObjectStorage _storage;

await _storage.UploadStreamAsync(bucket, key, stream, contentType);
```

## Thread Safety

All operations in `IObjectStorage` are:
- ✅ Thread-safe
- ✅ Async/await compatible
- ✅ Cancellation token aware
- ✅ Safe for concurrent use

## Performance Considerations

- **Streaming**: All upload/download operations use streams for memory efficiency
- **Presigned URLs**: Offload traffic to storage service, reduce server load
- **Connection Pooling**: MinIO SDK handles connection pooling automatically
- **Cancellation**: Support for cancellation tokens to abort long operations

## Dependencies

- **Minio** (>= 6.0.3): Official MinIO .NET SDK
- **Azure.Storage.Blobs** (>= 12.22.2): Azure Blob Storage SDK
- **Microsoft.Extensions.*** (>= 9.0.0): Configuration and DI abstractions

## License

Internal use only - LeadSheet E-commerce platform

## Support

For issues or questions:
1. Check existing documentation
2. Review coding instructions in `.github/copilot-instructions.md`
3. Contact the platform team
