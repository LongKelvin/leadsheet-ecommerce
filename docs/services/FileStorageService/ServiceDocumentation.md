# FileStorageService Documentation

## ServiceOverview

FileStorageService manages file storage operations using MinIO S3-compatible object storage for the LeadSheet E-commerce platform. It provides secure file upload, download, presigned URLs, file replacement, and integration with other microservices through event-driven architecture.

**Technology Stack:**
- ASP.NET Core 9.0
- MinIO (S3-compatible object storage)
- Entity Framework Core 9.0
- PostgreSQL 15
- MediatR (CQRS)
- FluentValidation
- RabbitMQ (MassTransit for event publishing)

**Running Environment:**
- Development HTTP: `http://localhost:5240`
- Docker: `http://filestorage:5004`

## ResponsibilitiesAndBoundaries

### Core Responsibilities
- File storage in MinIO (upload, download, delete)
- Presigned URL generation for direct client uploads
- File metadata management (PostgreSQL)
- File replacement workflow
- Public file access for anonymous users
- Event publishing for file lifecycle changes
- Integration with UserService, LeadService, and OrderService

### Boundary Rules
- Does NOT manage user authentication (delegates to ApiGateway/UserService)
- Does NOT own business entities (users, leadsheets, orders)
- Does NOT perform file processing (watermarking, compression, thumbnails)
- Stores files only - metadata and business logic remain in entity-owning services

## Architecture

### CQRS Pattern with MediatR

Commands and Queries organized under `Features/Files/`:

```
Features/
└── Files/
    ├── Upload/ (UploadFileCommand, UploadFileHandler, UploadFileValidator)
    ├── Download/ (DownloadFileQuery, DownloadFileStreamQuery, DownloadFileHandler)
    ├── Delete/ (DeleteFileCommand, DeleteFileHandler, DeleteFileValidator)
    ├── GenerateUploadUrl/ (GenerateUploadUrlCommand, GenerateUploadUrlHandler)
    ├── ConfirmUpload/ (ConfirmUploadCommand, ConfirmUploadHandler)
    ├── ReplaceFile/ (ReplaceFileCommand, ReplaceFileHandler)
    ├── ConfirmReplacement/ (ConfirmReplacementCommand, ConfirmReplacementHandler)
    ├── Share/ (ShareFileCommand, ShareFileHandler, ShareFileValidator)
    └── List/ (ListFilesQuery, ListFilesHandler, ListFilesValidator)
```

### MinIO Integration Architecture

```
Client → ApiGateway → FileStorageService
                            ↓
                     MinioClient (Minio.AspNetCore)
                            ↓
                     MinIO Storage (S3-compatible)
                            ↓
                     leadsheet-files bucket
```

### Presigned URL Workflow (Draft LeadSheet Upload)

```
1. LeadService → POST /api/files/leadsheet/presign (GenerateUploadUrlCommand)
2. FileStorageService generates presigned URL from MinIO
3. Return { uploadUrl, objectKey, fileId, expiresAt }
4. Client uploads directly to MinIO using presigned URL
5. Client → POST /api/files/confirm-upload (ConfirmUploadCommand)
6. FileStorageService saves metadata in PostgreSQL
7. Publish FileUploadedIntegrationEvent to RabbitMQ
8. LeadService consumes event and updates leadsheet status
```

### File Replacement Workflow

```
1. Client → POST /api/files/replace { fileId, newFile }
2. FileStorageService uploads new file to MinIO
3. Mark old file as replaced (soft delete)
4. Publish FileReplacedIntegrationEvent
5. Return new file metadata
6. Client → POST /api/files/replace/confirm { fileId }
7. Hard delete old file from MinIO
```

## ApiEndpoints

### File Operations

| Method | Path | Auth Required | Description |
|--------|------|---------------|-------------|
| GET | `/api/files/{id}` | Yes | Download file (returns presigned URL) |
| GET | `/api/files/public/{id}` | No | Download public file without authentication |
| POST | `/api/files/upload` | Yes | Upload file with multipart/form-data |
| POST | `/api/files/upload-url` | Yes | Generate presigned URL for direct upload |
| POST | `/api/files/confirm-upload` | Yes | Confirm upload and save metadata |
| POST | `/api/files/replace` | Yes | Replace existing file |
| POST | `/api/files/replace/confirm` | Yes | Confirm file replacement |
| DELETE | `/api/files/{id}` | Yes | Delete file from storage |
| POST | `/api/files/share` | Yes | Share file with specific users |
| GET | `/api/files/list` | Yes | List files by user/entity |

### LeadSheet-Specific Endpoints

| Method | Path | Auth Required | Description |
|--------|------|---------------|-------------|
| POST | `/api/files/leadsheet/presign` | Yes | Generate presigned URL for leadsheet upload |
| GET | `/api/files/leadsheet/{leadSheetId}/files` | Yes | List files for specific leadsheet |

### Health Check

| Method | Path | Auth Required | Description |
|--------|------|---------------|-------------|
| GET | `/api/health` | No | Service health status |

## CommandsAndQueries

### Upload Commands

#### UploadFileCommand
```csharp
public class UploadFileCommand : IRequest<FileResponseDto>
{
    public FileUploadDto File { get; set; }
    public Guid UserId { get; set; }
    public Guid? LeadSheetId { get; set; }
    public Guid? ProductId { get; set; }
    public Guid? OrderId { get; set; }
    public string? Purpose { get; set; } // avatar, audio, main, watermarked
    public string? EntityType { get; set; } // user, leadsheet, product, order
    public Guid? EntityId { get; set; }
    public List<string>? UserRoles { get; set; }
    public string AuthToken { get; set; }
    public List<string> Tags { get; set; }
}
```

**Validation Rules:**
- File: Required, max 50MB
- UserId: Required GUID
- Purpose: Optional, max 50 characters
- EntityType: Optional, max 50 characters
- EntityId: Optional GUID

**Handler:** `UploadFileHandler`
- Validates user authorization via UserServiceClient
- Generates object key based on entity type and purpose
- Uploads file to MinIO bucket
- Saves metadata to PostgreSQL
- Publishes FileUploadedIntegrationEvent
- Returns FileResponseDto with presigned download URL

#### GenerateUploadUrlCommand
```csharp
public class GenerateUploadUrlCommand : IRequest<GenerateUploadUrlResponseDto>
{
    public string FileName { get; set; }
    public string ContentType { get; set; }
    public string Purpose { get; set; }
    public string EntityType { get; set; }
    public Guid EntityId { get; set; }
    public Guid UserId { get; set; }
    public long? FileSize { get; set; }
    public string? Metadata { get; set; }
    public string AuthToken { get; set; }
    public List<string>? UserRoles { get; set; }
    public string? ReplaceFileId { get; set; }
}
```

**Handler:** `GenerateUploadUrlHandler`
- Validates user authorization
- Generates unique object key
- Creates presigned upload URL from MinIO (7-day expiry)
- Saves pending file metadata with `UploadCompleted=false`
- Returns upload URL, object key, and file ID

#### ConfirmUploadCommand
```csharp
public class ConfirmUploadCommand : IRequest<FileResponseDto>
{
    public Guid FileId { get; set; }
    public Guid UserId { get; set; }
    public string AuthToken { get; set; }
}
```

**Handler:** `ConfirmUploadHandler`
- Validates file exists and belongs to user
- Sets `UploadCompleted=true` in database
- Publishes FileUploadedIntegrationEvent to RabbitMQ
- Returns FileResponseDto with presigned download URL

### Download Queries

#### DownloadFileQuery
```csharp
public class DownloadFileQuery : IRequest<FileResponseDto>
{
    public Guid FileId { get; set; }
    public Guid UserId { get; set; }
    public string AuthToken { get; set; }
}
```

**Handler:** `DownloadFileQueryHandler`
- Retrieves file metadata from database
- Validates user has access to file
- Generates presigned download URL from MinIO (1-hour expiry)
- Returns FileResponseDto with URL

#### DownloadFileStreamQuery
```csharp
public class DownloadFileStreamQuery : IRequest<FileStreamResult?>
{
    public Guid FileId { get; set; }
    public Guid UserId { get; set; }
}
```

**Handler:** `DownloadFileStreamQueryHandler`
- Streams file directly from MinIO
- Used for public downloads (no auth required)
- Returns FileStreamResult with content type headers

### File Management Commands

#### ReplaceFileCommand
```csharp
public class ReplaceFileCommand : IRequest<ReplaceFileResponseDto>
{
    public Guid FileId { get; set; }
    public FileUploadDto NewFile { get; set; }
    public Guid UserId { get; set; }
    public string AuthToken { get; set; }
}
```

**Handler:** `ReplaceFileHandler`
- Validates user owns original file
- Uploads new file to MinIO
- Marks old file as replaced (`IsReplaced=true`)
- Publishes FileReplacedIntegrationEvent
- Returns new file metadata

#### ConfirmReplacementCommand
```csharp
public class ConfirmReplacementCommand : IRequest<ConfirmReplacementResponseDto>
{
    public Guid OldFileId { get; set; }
    public Guid NewFileId { get; set; }
    public Guid UserId { get; set; }
}
```

**Handler:** `ConfirmReplacementHandler`
- Deletes old file from MinIO (hard delete)
- Updates database to remove old file reference
- Returns success confirmation

#### DeleteFileCommand
```csharp
public class DeleteFileCommand : IRequest<bool>
{
    public Guid FileId { get; set; }
    public Guid UserId { get; set; }
    public string AuthToken { get; set; }
}
```

**Handler:** `DeleteFileHandler`
- Validates user owns file
- Deletes file from MinIO
- Deletes metadata from PostgreSQL
- Publishes FileDeletedEvent
- Returns success boolean

#### ShareFileCommand
```csharp
public class ShareFileCommand : IRequest<bool>
{
    public Guid FileId { get; set; }
    public List<Guid> SharedWithUserIds { get; set; }
    public Guid UserId { get; set; }
}
```

**Handler:** `ShareFileHandler`
- Updates file permissions in database
- Publishes FileSharedEvent
- Returns success boolean

### List Queries

#### ListFilesQuery
```csharp
public class ListFilesQuery : IRequest<List<FileListItemDto>>
{
    public Guid? UserId { get; set; }
    public Guid? LeadSheetId { get; set; }
    public string? EntityType { get; set; }
    public Guid? EntityId { get; set; }
}
```

**Handler:** `ListFilesHandler`
- Queries files by user, entity, or leadsheet
- Returns list of file metadata without presigned URLs
- Supports filtering by multiple criteria

## Events

### PublishedEvents

#### FileUploadedIntegrationEvent

Published to RabbitMQ when file upload is confirmed.

**Event Structure:**
```csharp
public class FileUploadedIntegrationEvent
{
    public string EventType { get; set; } = "FileUploadedEvent";
    public Guid FileId { get; set; }
    public string ObjectKey { get; set; }
    public Guid OwnerId { get; set; }
    public DateTime UploadedAt { get; set; }
    public string Purpose { get; set; }
    public string EntityType { get; set; }
    public Guid EntityId { get; set; }
    public string FileName { get; set; }
    public string ContentType { get; set; }
    public long FileSize { get; set; }
    public string StorageProvider { get; set; } = "MinIO";
    public string PublicUrl { get; set; }
}
```

**Consumers:**
- UserService: Updates user profile when `EntityType == "user"` and `Purpose == "avatar"`
- LeadService: Updates leadsheet when `EntityType == "leadsheet"` and `Purpose == "main"`

**Exchange:** `filestorage.events` (Fanout)
**Queues:** `userservice.file.uploaded`, `leadservice.file.uploaded`

#### FileReplacedIntegrationEvent

Published when file replacement is confirmed.

**Event Structure:**
```csharp
public class FileReplacedIntegrationEvent
{
    public Guid OldFileId { get; set; }
    public Guid NewFileId { get; set; }
    public string NewObjectKey { get; set; }
    public Guid UserId { get; set; }
    public DateTime ReplacedAt { get; set; }
}
```

**Consumers:** Services that cached old file references

### ConsumedEvents

Currently, FileStorageService does NOT consume events from other services.

**Known Limitation:** No event consumers for user deletion or entity cleanup.

## DataStorage

### Database: PostgreSQL

**Database Name:** `leadsheet_files`

**Connection String Pattern:**
```
Host={POSTGRES_HOST};Port={POSTGRES_PORT};Database={FILE_STORAGE_DB_NAME};Username={POSTGRES_USER};Password={POSTGRES_PASSWORD}
```

### Entity Models

#### StoredFile
```csharp
public class StoredFile
{
    public Guid Id { get; set; }
    public string ObjectKey { get; set; } // MinIO object path
    public string FileName { get; set; }
    public string ContentType { get; set; }
    public long FileSize { get; set; }
    public Guid UploadedBy { get; set; }
    public string EntityType { get; set; } // user, leadsheet, product, order
    public Guid EntityId { get; set; }
    public string Purpose { get; set; } // avatar, main, watermarked, audio
    public bool IsTemporary { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public bool IsReplaced { get; set; }
    public Guid? ReplacedBy { get; set; }
    public bool UploadCompleted { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
```

### MinIO Storage

**Bucket:** `leadsheet-files`

**Object Key Pattern:**
- User avatars: `users/{userId}/avatar/{fileId}.{ext}`
- Leadsheet main files: `leadsheets/{leadsheetId}/main/{fileId}.{ext}`
- Leadsheet watermarked: `leadsheets/{leadsheetId}/watermarked/{userId}/{fileId}.{ext}`
- Order delivery files: `orders/{orderId}/delivery/{leadsheetId}/{fileId}.{ext}`

### Database Schema

Tables:
- `StoredFiles`: File metadata and references
- `FileSharing`: File sharing permissions (if implemented)

## AuthenticationAndAuthorization

### Gateway-Based Authentication

**Primary:** Gateway authentication scheme trusts X-User-Id header from ApiGateway

**Fallback:** JWT Bearer token validation against UserService authority

**Configuration:**
```csharp
.AddAuthentication("Gateway")
    .AddScheme<GatewayAuthenticationSchemeOptions, GatewayAuthenticationHandler>(
        "Gateway", options => { })
    .AddJwtBearer("JWT", options =>
    {
        options.Authority = Environment.GetEnvironmentVariable("OIDC_AUTHORITY") ?? "http://localhost:5134";
        options.RequireHttpsMetadata = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateAudience = false,
            ValidateIssuer = true,
            ValidIssuer = Environment.GetEnvironmentVariable("OIDC_AUTHORITY"),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });
```

### Authorization Policy

**RequireFileAccess Policy:**
```csharp
.AddPolicy("RequireFileAccess", policy =>
{
    policy.RequireAuthenticatedUser();
    // Trust that gateway has already validated the user
});
```

### User Context Extraction

**UserContextService** extracts user identity from:
1. Gateway headers: `X-User-Id`, `X-User-Email`, `X-User-Roles`
2. JWT claims: `sub`, `email`, `role`

## InterServiceCommunication

### Outbound Calls

#### UserService
- **Endpoint:** `POST /api/users/validate`
- **Purpose:** Validate user authorization before file operations
- **Authentication:** Bearer token forwarded from client

**HttpClient Configuration:**
```csharp
services.AddHttpClient<UserServiceClient>((sp, client) =>
{
    var uriProvider = sp.GetRequiredService<IServiceUriProvider>();
    client.BaseAddress = new Uri(uriProvider.GetServiceUri(ServiceNames.UserService));
});
```

### Inbound Calls

FileStorageService receives requests from:
- **ApiGateway**: All client requests routed through gateway
- **UserService**: Profile image uploads
- **LeadService**: Leadsheet file uploads (draft workflow)
- **OrderService**: Delivery file generation (watermarking)

## ErrorHandlingAndValidation

### Validation Strategy

FluentValidation for all commands:

```csharp
public class UploadFileValidator : AbstractValidator<UploadFileCommand>
{
    public UploadFileValidator()
    {
        RuleFor(x => x.File)
            .NotNull()
            .WithMessage("File is required");
        
        RuleFor(x => x.File.Size)
            .LessThanOrEqualTo(52428800) // 50 MB
            .WithMessage("File size must not exceed 50 MB");
        
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("UserId is required");
    }
}
```

### Error Response Format

**Success:**
```json
{
  "fileId": "guid",
  "objectKey": "users/guid/avatar/guid.png",
  "fileName": "profile.png",
  "contentType": "image/png",
  "fileSize": 1024000,
  "uploadedAt": "2024-01-15T10:30:00Z",
  "downloadUrl": "https://minio:9000/leadsheet-files/..."
}
```

**Failure:**
```json
{
  "error": "File upload failed",
  "details": ["File size exceeds limit", "Invalid file type"]
}
```

### Common Error Scenarios

| Scenario | HTTP Status | Error Message |
|----------|-------------|---------------|
| File not found | 404 | "File not found" |
| Unauthorized access | 403 | "User does not have access to this file" |
| File too large | 400 | "File size exceeds 50 MB limit" |
| Invalid file type | 400 | "File type not supported" |
| MinIO connection failure | 500 | "Storage service unavailable" |
| Database error | 500 | "Failed to save file metadata" |

## ConfigurationAndEnvironmentVariables

### Required Environment Variables

| Variable | Development Default | Docker Default | Purpose |
|----------|-------------------|----------------|---------|
| `FILE_STORAGE_PORT` | 5240 | 5004 | HTTP port |
| `POSTGRES_HOST` | localhost | postgres | PostgreSQL hostname |
| `POSTGRES_PORT` | 5432 | 5432 | PostgreSQL port |
| `POSTGRES_USER` | postgres | postgres | PostgreSQL username |
| `POSTGRES_PASSWORD` | (required) | (required) | PostgreSQL password |
| `FILE_STORAGE_DB_NAME` | leadsheet_files | leadsheet_files | Database name |
| `MINIO_ENDPOINT` | localhost:9000 | minio:9000 | MinIO endpoint |
| `MINIO_ACCESS_KEY` | minioadmin | minioadmin | MinIO access key |
| `MINIO_SECRET_KEY` | minioadmin | minioadmin | MinIO secret key |
| `MINIO_BUCKET_NAME` | leadsheet-files | leadsheet-files | Bucket name |
| `RABBITMQ_HOST` | localhost | rabbitmq | RabbitMQ hostname |
| `RABBITMQ_PORT` | 5672 | 5672 | RabbitMQ port |
| `RABBITMQ_USERNAME` | guest | guest | RabbitMQ username |
| `RABBITMQ_PASSWORD` | guest | guest | RabbitMQ password |
| `OIDC_AUTHORITY` | http://localhost:5134 | http://userservice:5000 | JWT issuer |

### Storage Configuration Pattern

**appsettings.json:**
```json
{
  "Storage": {
    "Endpoint": "MINIO_ENDPOINT",
    "AccessKey": "MINIO_ACCESS_KEY",
    "SecretKey": "MINIO_SECRET_KEY",
    "BucketName": "MINIO_BUCKET_NAME"
  }
}
```

**Double-Indirection Pattern:**
1. Configuration keys reference environment variable names
2. ServiceCollectionExtensions resolves actual values from environment
3. Enables consistent configuration across dev/staging/prod

## KnownLimitations

1. **No File Processing**: Watermarking, compression, and thumbnail generation are not implemented. Files are stored as-is.

2. **No Virus Scanning**: Uploaded files are not scanned for malware or viruses before storage.

3. **Fixed Bucket**: All files stored in single `leadsheet-files` bucket. No support for multiple buckets or storage tiers.

4. **Presigned URL Expiry**: Download URLs expire after 1 hour, upload URLs after 7 days. No configuration for custom expiry times.

5. **No CDN Integration**: Files served directly from MinIO without CDN caching. Performance may degrade with high traffic.

6. **No File Versioning**: File replacement deletes old versions. No history or rollback capability.

7. **No Quota Management**: No limits on storage per user or entity. Unlimited uploads allowed.

8. **No Event Consumption**: Service does not consume events from other services (e.g., user deletion, entity cleanup).

9. **Synchronous User Validation**: File operations wait for UserService validation response. If UserService is slow/unavailable, uploads fail.

10. **No Public File List**: Public files cannot be listed. Only direct access via file ID is supported.

11. **No File Search**: No full-text search or metadata search capabilities. Files can only be listed by exact entity/user ID.

12. **SSL Configuration Issues**: MinIO SSL/HTTPS configuration may not work correctly in development environment due to self-signed certificates.
