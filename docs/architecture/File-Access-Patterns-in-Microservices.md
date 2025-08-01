# File Access Patterns in Microservices Architecture

## Problem Statement

When implementing file storage in a microservices architecture, one of the key challenges is how frontend applications should access files stored in dedicated file storage services. The issue arises because:

1. **Frontend runs on**: `localhost:4200` (Angular dev server)
2. **File Storage Service runs on**: `localhost:5240` (UserService backend)
3. **MinIO storage runs on**: `localhost:9000` (S3-compatible storage)
4. **API Gateway runs on**: `localhost:5041` (Ocelot gateway)

## Current Problem

The frontend is receiving URLs like:
```
http://localhost:4200/users/9194ca5f-cdb6-4b82-be5c-615cbe6c5fa9/avatar/74cb8119-ce5c-4fe6-9faf-6490071d3be9.png
```

But it should be accessing files through the proper microservice infrastructure.

## Analysis of File Access Patterns

### Pattern 1: Direct Storage Access (❌ Anti-Pattern)
```
Frontend → MinIO Storage (localhost:9000)
```
**Problems:**
- Exposes internal storage infrastructure to frontend
- CORS issues across different origins
- No authentication/authorization control
- Breaks microservice encapsulation
- Storage URL changes break frontend

### Pattern 2: Service-Direct Access (⚠️ Limited Use)
```
Frontend → FileStorageService (localhost:5240)
```
**Problems:**
- Bypasses API Gateway authentication
- CORS configuration required for each service
- No unified routing/rate limiting
- Frontend needs to know all service endpoints

### Pattern 3: Gateway-Mediated Access (✅ Recommended)
```
Frontend → API Gateway (localhost:5041) → FileStorageService → MinIO
```
**Benefits:**
- Centralized authentication/authorization
- Single origin for frontend (no CORS issues)
- Unified routing and rate limiting
- Service discovery abstraction
- Security policies enforcement

### Pattern 4: CDN/Proxy Pattern (🌟 Production Ideal)
```
Frontend → CDN/Reverse Proxy → API Gateway → FileStorageService
```
**Benefits:**
- Optimal performance with caching
- Global content distribution
- Bandwidth optimization
- Additional security layers

## Recommended Solution: Gateway-Mediated File Access

### Architecture Flow
```
┌─────────────┐    ┌─────────────┐    ┌─────────────────┐    ┌─────────────┐
│   Angular   │    │   Ocelot    │    │ FileStorage     │    │   MinIO     │
│  Frontend   │    │ API Gateway │    │   Service       │    │  Storage    │
│ :4200       │    │ :5041       │    │ :5240           │    │ :9000       │
└─────┬───────┘    └─────┬───────┘    └─────┬───────────┘    └─────┬───────┘
      │                  │                  │                      │
      │ GET /api/files/  │                  │                      │
      │ {fileId}         │                  │                      │
      ├─────────────────►│                  │                      │
      │                  │ GET /files/{id}  │                      │
      │                  ├─────────────────►│                      │
      │                  │                  │ MinIO GetObject      │
      │                  │                  ├─────────────────────►│
      │                  │                  │ ◄─────────────────────┤
      │                  │ ◄─────────────────┤ File Stream          │
      │ ◄─────────────────┤ File Stream      │                      │
      │ File Stream      │                  │                      │
```

### Implementation Strategy

#### 1. API Gateway Configuration (Ocelot)
```json
{
  "Routes": [
    {
      "DownstreamPathTemplate": "/api/files/{everything}",
      "DownstreamScheme": "http",
      "DownstreamHostAndPorts": [
        {
          "Host": "filestorage-service",
          "Port": 5240
        }
      ],
      "UpstreamPathTemplate": "/api/files/{everything}",
      "UpstreamHttpMethod": ["GET", "POST", "DELETE"],
      "AuthenticationOptions": {
        "AuthenticationProviderKey": "Bearer"
      },
      "RateLimitOptions": {
        "ClientWhitelist": [],
        "EnableRateLimiting": true,
        "Period": "1m",
        "PeriodTimespan": 60,
        "Limit": 100
      }
    }
  ]
}
```

#### 2. FileStorageService Endpoint
```csharp
[HttpGet("{fileId}")]
public async Task<IActionResult> GetFile(Guid fileId)
{
    // Validate user permissions
    var hasAccess = await _authorizationService.CanAccessFile(fileId, User);
    if (!hasAccess)
        return Forbid();

    // Get file metadata and stream
    var fileStream = await _fileStorageService.GetFileStreamAsync(fileId);
    var contentType = await _metadataService.GetContentTypeAsync(fileId);
    var fileName = await _metadataService.GetFileNameAsync(fileId);

    return File(fileStream, contentType, fileName);
}
```

#### 3. Frontend URL Generation
```typescript
// UserService method
getFileUrl(fileId: string): string {
  // Always route through API Gateway
  return `${this.apiBaseUrl}/api/files/${fileId}`;
}

// Component usage
getAvatarImageUrl(): string {
  if (this.profilePictureFileId) {
    return this.userService.getFileUrl(this.profilePictureFileId);
  }
  
  // Fallback to generated avatar
  const avatarText = this.userTextAvatar || '??';
  return `https://ui-avatars.com/api/?name=${encodeURIComponent(avatarText)}&background=random&color=fff&size=128`;
}
```

## Alternative Patterns for Different Scenarios

### Secure Pre-signed URLs Pattern
For scenarios requiring temporary, secure access:

```typescript
// Backend generates time-limited URLs
[HttpGet("{fileId}/secure-url")]
public async Task<IActionResult> GetSecureFileUrl(Guid fileId)
{
    var secureUrl = await _fileStorageService.GeneratePresignedUrlAsync(fileId, TimeSpan.FromHours(1));
    return Ok(new { url = secureUrl, expiresAt = DateTime.UtcNow.AddHours(1) });
}

// Frontend uses temporary URLs
async getSecureAvatarUrl(): Promise<string> {
  if (this.profilePictureFileId) {
    const response = await this.userService.getSecureFileUrl(this.profilePictureFileId).toPromise();
    return response.url;
  }
  return this.getFallbackAvatarUrl();
}
```

### Streaming with Caching Pattern
For performance optimization:

```csharp
[HttpGet("{fileId}")]
[ResponseCache(Duration = 3600, VaryByQueryKeys = new[] { "fileId" })]
public async Task<IActionResult> GetFileWithCaching(Guid fileId)
{
    // Add caching headers
    Response.Headers.Add("Cache-Control", "public, max-age=3600");
    Response.Headers.Add("ETag", await _metadataService.GetETagAsync(fileId));
    
    // Check if client has cached version
    if (Request.Headers.IfNoneMatch.Any(etag => etag.Value == await _metadataService.GetETagAsync(fileId)))
    {
        return StatusCode(304); // Not Modified
    }

    return await GetFile(fileId);
}
```

## Implementation Priorities

### Phase 1: Basic Gateway Routing ⭐⭐⭐
1. Configure Ocelot to route `/api/files/*` to FileStorageService
2. Update FileStorageService to serve files directly
3. Update frontend to use gateway URLs

### Phase 2: Authentication & Authorization ⭐⭐
1. Implement file access permissions
2. Add JWT token validation
3. User-specific file access controls

### Phase 3: Performance Optimization ⭐
1. Add response caching
2. Implement ETag support
3. Add compression for text files

### Phase 4: Production Readiness
1. CDN integration
2. Rate limiting
3. Monitoring and analytics

## Security Considerations

### Access Control
- All file access must go through authentication
- Users can only access their own files or public files
- Admin users have broader access permissions

### URL Security
- No direct MinIO URLs exposed to frontend
- File IDs don't reveal internal structure
- Optional time-limited access tokens

### CORS Configuration
```csharp
// API Gateway CORS setup
services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", builder =>
    {
        builder.WithOrigins("http://localhost:4200", "https://yourdomain.com")
               .AllowAnyMethod()
               .AllowAnyHeader()
               .AllowCredentials();
    });
});
```

## Development vs Production URLs

### Development Environment
```typescript
const API_CONFIG = {
  development: {
    apiGateway: 'http://localhost:5041',
    fileBaseUrl: 'http://localhost:5041/api/files'
  },
  production: {
    apiGateway: 'https://api.leadsheet.com',
    fileBaseUrl: 'https://api.leadsheet.com/api/files'
  }
};
```

### Environment-Aware Configuration
```typescript
@Injectable()
export class ConfigService {
  private readonly config = environment.production ? API_CONFIG.production : API_CONFIG.development;
  
  getFileUrl(fileId: string): string {
    return `${this.config.fileBaseUrl}/${fileId}`;
  }
}
```

## Benefits of Gateway-Mediated Approach

### Technical Benefits
- **Single Origin**: No CORS complexity
- **Centralized Auth**: JWT validation in one place  
- **Service Discovery**: Frontend doesn't need to know service locations
- **Rate Limiting**: Centralized traffic control
- **Monitoring**: Single point for request/response logging

### Business Benefits
- **Security**: Controlled access to all files
- **Scalability**: Easy to add CDN or caching layers
- **Maintainability**: Changes to storage don't affect frontend
- **Compliance**: Easier to implement data protection policies

## Next Steps

1. **Immediate Fix**: Implement basic gateway routing for file access
2. **Short Term**: Add authentication and basic caching
3. **Medium Term**: Implement comprehensive file access patterns
4. **Long Term**: Production optimization with CDN integration

This approach ensures that file access follows microservice principles while providing optimal performance and security.
