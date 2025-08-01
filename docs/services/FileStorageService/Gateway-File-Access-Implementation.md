# Immediate Fix: Gateway-Mediated File Access Implementation

## Current Problem Analysis

The frontend is receiving this URL structure:
```
http://localhost:4200/users/9194ca5f-cdb6-4b82-be5c-615cbe6c5fa9/avatar/74cb8119-ce5c-4fe6-9faf-6490071d3be9.png
```

This URL is constructed incorrectly because:
1. It uses the frontend's origin (`localhost:4200`) 
2. It should route through the API Gateway (`localhost:5041`)
3. The path structure doesn't match our gateway routing

## Root Cause

Looking at the FileUrlResolver service in the backend, it's likely generating URLs with the wrong base path. The service should generate URLs that point to the API Gateway, not directly to storage or using relative paths.

## Solution Steps

### Step 1: Fix FileUrlResolver Service (Backend)

The `FileUrlResolver` service should generate URLs that route through the API Gateway:

```csharp
// FileStorageService.Infrastructure/Services/FileUrlResolver.cs
public class FileUrlResolver : IFileUrlResolver
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<FileUrlResolver> _logger;

    public async Task<string?> ResolveFileUrlAsync(Guid fileId, CancellationToken cancellationToken = default)
    {
        if (fileId == Guid.Empty)
            return null;

        try
        {
            // Generate URL that routes through API Gateway
            var apiGatewayBaseUrl = GetApiGatewayBaseUrl();
            var fileUrl = $"{apiGatewayBaseUrl}/api/files/{fileId}";
            
            _logger.LogDebug("Resolved file URL for {FileId}: {FileUrl}", fileId, fileUrl);
            return fileUrl;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to resolve URL for file {FileId}", fileId);
            return null;
        }
    }

    private string GetApiGatewayBaseUrl()
    {
        // Use environment-aware configuration
        var isDockerEnvironment = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true";
        
        if (isDockerEnvironment)
        {
            return _configuration["ApiGateway:InternalUrl"] ?? "http://apigateway:8000";
        }
        else
        {
            return _configuration["ApiGateway:ExternalUrl"] ?? "http://localhost:5041";
        }
    }
}
```

### Step 2: Add Configuration Settings

Update `appsettings.json` files with API Gateway URLs:

```json
// appsettings.Development.json
{
  "ApiGateway": {
    "ExternalUrl": "http://localhost:5041",
    "InternalUrl": "http://localhost:5041"
  }
}

// appsettings.Docker.json  
{
  "ApiGateway": {
    "ExternalUrl": "http://localhost:5041",
    "InternalUrl": "http://apigateway:8000"
  }
}

// appsettings.Production.json
{
  "ApiGateway": {
    "ExternalUrl": "https://api.leadsheet.com",
    "InternalUrl": "http://apigateway:8000"
  }
}
```

### Step 3: Configure API Gateway Routing (Ocelot)

Add file access routing to the API Gateway configuration:

```json
// ApiGateway/ocelot.json or ocelot.Development.json
{
  "Routes": [
    // ... existing routes ...
    {
      "DownstreamPathTemplate": "/api/files/{fileId}",
      "DownstreamScheme": "http",
      "DownstreamHostAndPorts": [
        {
          "Host": "localhost",
          "Port": 5240
        }
      ],
      "UpstreamPathTemplate": "/api/files/{fileId}",
      "UpstreamHttpMethod": ["GET"],
      "AuthenticationOptions": {
        "AuthenticationProviderKey": "Bearer"
      }
    },
    {
      "DownstreamPathTemplate": "/api/files/{everything}",
      "DownstreamScheme": "http", 
      "DownstreamHostAndPorts": [
        {
          "Host": "localhost",
          "Port": 5240
        }
      ],
      "UpstreamPathTemplate": "/api/files/{everything}",
      "UpstreamHttpMethod": ["GET", "POST", "PUT", "DELETE"],
      "AuthenticationOptions": {
        "AuthenticationProviderKey": "Bearer"
      }
    }
  ]
}
```

### Step 4: Implement File Download Endpoint

Add a controller method in FileStorageService to serve files:

```csharp
// FileStorageService.Api/Controllers/FilesController.cs
[ApiController]
[Route("api/files")]
public class FilesController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<FilesController> _logger;

    [HttpGet("{fileId}")]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetFile(Guid fileId, CancellationToken cancellationToken)
    {
        try
        {
            var query = new GetFileQuery { FileId = fileId };
            var result = await _mediator.Send(query, cancellationToken);

            if (!result.IsSuccess)
            {
                return NotFound(result.Message);
            }

            var fileData = result.Data;
            
            // Set appropriate headers
            Response.Headers.Add("Content-Disposition", $"inline; filename=\"{fileData.FileName}\"");
            Response.Headers.Add("Cache-Control", "public, max-age=3600");
            
            return File(fileData.Stream, fileData.ContentType, fileData.FileName);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving file {FileId}", fileId);
            return StatusCode(500, "Internal server error");
        }
    }
}
```

### Step 5: Create GetFileQuery Handler

```csharp
// FileStorageService.Application/Features/Files/GetFile/GetFileQuery.cs
public class GetFileQuery : IRequest<Result<FileDownloadDto>>
{
    public Guid FileId { get; set; }
}

public class FileDownloadDto
{
    public Stream Stream { get; set; }
    public string ContentType { get; set; }
    public string FileName { get; set; }
    public long Size { get; set; }
}

// GetFileQueryHandler.cs
public class GetFileQueryHandler : IRequestHandler<GetFileQuery, Result<FileDownloadDto>>
{
    private readonly IFileStorageService _fileStorageService;
    private readonly IMetadataRepository _metadataRepository;
    private readonly IUserValidationService _userValidationService;

    public async Task<Result<FileDownloadDto>> Handle(GetFileQuery request, CancellationToken cancellationToken)
    {
        // Get file metadata
        var metadata = await _metadataRepository.GetByIdAsync(request.FileId, cancellationToken);
        if (metadata == null)
        {
            return Result<FileDownloadDto>.Failure("File not found");
        }

        // Check permissions (simplified - you may want more complex logic)
        var currentUserId = GetCurrentUserId(); // From JWT claims
        if (metadata.UploadedBy != currentUserId && !metadata.IsPublic)
        {
            return Result<FileDownloadDto>.Failure("Access denied");
        }

        // Get file stream from storage
        var stream = await _fileStorageService.GetFileStreamAsync(metadata.ObjectKey, cancellationToken);
        
        return Result<FileDownloadDto>.Success(new FileDownloadDto
        {
            Stream = stream,
            ContentType = metadata.ContentType,
            FileName = metadata.FileName,
            Size = metadata.FileSize
        });
    }
}
```

### Step 6: Update Frontend Configuration

Ensure the frontend uses the correct API base URL:

```typescript
// src/environments/environment.ts
export const environment = {
  production: false,
  apiUrl: 'http://localhost:5041/api'  // API Gateway URL
};

// src/environments/environment.prod.ts
export const environment = {
  production: true,
  apiUrl: 'https://api.leadsheet.com/api'  // Production API Gateway URL
};
```

### Step 7: Verify Frontend Service Configuration

The frontend should already be using the environment configuration:

```typescript
// UserService or base API service
constructor(private http: HttpClient) {
  this.baseUrl = environment.apiUrl;
}

// File URL generation (this should work automatically with the backend fix)
getFileUrl(fileId: string): string {
  return `${this.baseUrl}/files/${fileId}`;
}
```

## Testing the Fix

### 1. Start all services:
```bash
# Start infrastructure
docker-compose -f devops/docker-compose.yaml --profile infrastructure up -d

# Start API Gateway
cd src/backend/ApiGateway && dotnet run

# Start FileStorageService  
cd src/backend/FileStorageService && dotnet run

# Start UserService
cd src/backend/UserService && dotnet run

# Start frontend
cd src/frontend/LeadSheetFrontend && ng serve
```

### 2. Test file access:
1. Upload a profile picture
2. Verify the URL returned looks like: `http://localhost:5041/api/files/{fileId}`
3. Test that the image displays correctly in the frontend
4. Check browser network tab to confirm requests go to port 5041

## Expected URL Flow After Fix

**Before (Broken):**
```
Frontend receives: http://localhost:4200/users/.../avatar/file.png
Browser requests: http://localhost:4200/users/.../avatar/file.png (404 Not Found)
```

**After (Fixed):**
```
Frontend receives: http://localhost:5041/api/files/74cb8119-ce5c-4fe6-9faf-6490071d3be9
Browser requests: http://localhost:5041/api/files/74cb8119-ce5c-4fe6-9faf-6490071d3be9
API Gateway routes to: http://localhost:5240/api/files/74cb8119-ce5c-4fe6-9faf-6490071d3be9
FileStorageService streams file from MinIO (Success!)
```

## Benefits of This Approach

1. **Immediate Fix**: Resolves the 404 error by routing through proper architecture
2. **Security**: All file access goes through authentication
3. **Scalability**: Easy to add caching, CDN, or other optimizations later
4. **Maintainability**: Frontend doesn't need to know about internal service ports
5. **Production Ready**: Same pattern works in Docker and production environments

This solution follows microservice best practices and provides a solid foundation for file access in your application.
