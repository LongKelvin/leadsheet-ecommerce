# LeadSheet E-commerce - AI Coding Instructions

## Architecture Overview

This is a **microservices e-commerce platform** built with .NET 9, Angular, and Docker using **Clean Architecture + CQRS + DDD patterns**.

### Core Services
- **ApiGateway** (Ocelot): Routes requests, handles authentication
- **UserService**: Identity management with OpenIddict OAuth2
- **FileStorageService**: File operations via MinIO S3-compatible storage
- **PaymentService, OrderService, LeadService**: Domain-specific business logic
- **Angular Frontend**: TypeScript SPA with Material Design

### Key Architectural Patterns
- **Clean Architecture**: Each service follows `Api → Application → Domain → Infrastructure` layers
- **CQRS with MediatR**: Commands/Queries separated, handlers in `Features/` folders
- **Event-Driven**: RabbitMQ messaging between services
- **Service Discovery**: Environment-aware URI resolution via `IServiceUriProvider`

## Critical Configuration Pattern: Double-Indirection

**IMPORTANT**: This project uses a unique config pattern where `appsettings.json` contains **keys** that reference `.env` values:

```json
// appsettings.json (contains KEYS, not values)
"RabbitMQ": {
  "Host": "RABBITMQ_HOST",     // This is a KEY
  "Port": "RABBITMQ_PORT"
}
```

```bash
# .env file (contains actual VALUES)
RABBITMQ_HOST=localhost
RABBITMQ_PORT=5672
```

```csharp
// Service registration pattern
var hostKey = config["RabbitMQ:Host"];           // Gets "RABBITMQ_HOST"
var actualHost = config[hostKey];                // Gets "localhost"
```

**Always use this pattern** when adding new configuration - never put actual values in appsettings.json.

## Development Workflow

### Local Development Setup
```powershell
# 1. Start infrastructure only (PostgreSQL, Redis, MinIO, RabbitMQ)
docker-compose -f devops/docker-compose.yaml --profile infrastructure up -d

# 2. Run specific services locally for debugging
.\devops\scripts\run-services-local.ps1 filestorage user gateway

# 3. Or run services individually in VS Code/Rider with F5
```

### Port Alignment Rules
- **Development**: Use actual `launchSettings.json` ports (5041, 5134, 5240, etc.)
- **Docker**: Use container ports (8000, 5000, 5004, etc.)
- **Always align**: `ServicePorts` constants ↔ `launchSettings.json` ↔ `appsettings.Development.json`

### Service Communication
Use the centralized pattern for inter-service calls:

```csharp
// ✅ Correct: Use constants and service discovery
services.AddHttpClient(ServiceNames.UserService, (sp, client) => {
    var uriProvider = sp.GetRequiredService<IServiceUriProvider>();
    client.BaseAddress = new Uri(uriProvider.GetServiceUri(ServiceNames.UserService));
});

// ❌ Wrong: Hardcoded URLs
client.BaseAddress = new Uri("http://localhost:5134");
```

## Coding Conventions

### MediatR Handlers Pattern
All business logic uses MediatR CQRS pattern:

```csharp
// Structure: Features/{Domain}/{Action}/{ActionHandler.cs}
UserService.Application.Features.Auth.Login.LoginUserHandler
FileStorageService.Application.Features.Files.Upload.UploadFileHandler

// Handler template
public class MyActionHandler : IRequestHandler<MyActionCommand, MyResult>
{
    // Constructor injection with required services
    public MyActionHandler(ILogger<MyActionHandler> logger, /*...*/) { }
    
    public async Task<MyResult> Handle(MyActionCommand request, CancellationToken cancellationToken)
    {
        // Implementation
    }
}
```

### Code Comments and Logging Guidelines
**IMPORTANT**: Never use icons (emojis) in source code, comments, or log messages. Icons should only be used in documentation files (.md).

```csharp
// ✅ Correct: Clean code comments without icons
_logger.LogInformation("User registration completed successfully for user {UserId}", userId);
_logger.LogError("Database connection failed during user lookup");

// ❌ Wrong: Using icons in code comments or logs
_logger.LogInformation("✅ User registration completed successfully for user {UserId}", userId);
_logger.LogError("❌ Database connection failed during user lookup");

// ✅ Correct: Descriptive comments without icons
// Validate user exists and has proper permissions
var user = await _userRepository.GetByIdAsync(request.UserId);

// ❌ Wrong: Using icons in code comments
// 🔍 Validate user exists and has proper permissions
var user = await _userRepository.GetByIdAsync(request.UserId);
```

**Icons are allowed in**:
- Documentation files (README.md, docs/*.md)
- Commit messages (optional)
- Pull request descriptions

**Icons are forbidden in**:
- C# source code files (.cs)
- Configuration files (.json, .yml, .yaml)
- Log messages and console output
- Code comments and XML documentation
- Error messages and validation messages

### Dependency Injection Layers
Each service follows this DI registration pattern:

```csharp
// Program.cs
builder.Services.AddApplication();               // MediatR, FluentValidation
builder.Services.AddInfrastructure(config);      // DB, Storage, Messaging
builder.Services.AddServiceCommunication(config); // HttpClients, Service Discovery

// Always use extension methods in DependencyInjection.cs files
```

### Database & Entity Framework
- **One PostgreSQL container** with multiple logical databases per service
- **Connection strings** built via `PostgresConnectionStringBuilder.BuildPostgresConnection()`
- **Migrations**: Each service manages its own `DbContext` and migrations

## Testing Patterns

### Unit Tests Structure
```csharp
// Location: {Service}.Tests/Application/{Feature}/
// Example: UserService.Tests/Application/Auth/Handlers/LoginUserHandlerTests.cs

[Fact]
public async Task Handle_ValidCredentials_ReturnsSuccessResult()
{
    // Arrange
    var handler = new LoginUserHandler(/*mocked dependencies*/);
    
    // Act
    var result = await handler.Handle(command, CancellationToken.None);
    
    // Assert
    result.IsSuccess.Should().BeTrue();
}
```

## Docker & Deployment

### Profile-Based Composition
```bash
# Infrastructure only
docker-compose --profile infrastructure up

# Specific services
docker-compose --profile gateway --profile user up

# All services
docker-compose --profile all up
```

### Environment Detection
Services auto-detect their environment:

```csharp
var isDockerEnvironment = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true" ||
                          Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Docker";
```

## Common Pitfalls to Avoid

1. **Configuration**: Never put actual values in `appsettings.json` - use the double-indirection pattern
2. **Service URLs**: Always use `IServiceUriProvider` and `ServiceNames` constants
3. **Port Conflicts**: Ensure `launchSettings.json` ports match `ServicePorts` constants
4. **DI Registration**: Missing service registrations cause startup failures - check `ServiceCollectionExtensions.cs`
5. **Type Conversion**: Config values are strings - parse to int/bool when needed: `int.TryParse(config[key], out var port)`

## FileStorageService Specific Patterns

### Complete File Upload Workflow (User Avatar Example)

**Step-by-step flow from API to Infrastructure when UserService requests avatar upload:**

```csharp
// 1. API Layer - Request Entry Point
[HttpPost("upload")]
public async Task<IActionResult> Upload([FromForm] UploadFileRequest request)
{
    var command = new UploadFileCommand
    {
        File = new FileUploadDto { Name = "avatar.png", Content = stream, ContentType = "image/png", Size = 1024000 },
        UserId = GetUserIdFromClaims(),     // "01982c52-1b5b-7640-b2a3-bc85df45e9ff"
        Purpose = "avatar",                 // Business context
        AuthToken = GetAuthToken()
    };
    return Ok(await _mediator.Send(command));
}

// 2. Application Layer - Business Logic
public class UploadFileHandler : IRequestHandler<UploadFileCommand, FileResponseDto>
{
    public async Task<FileResponseDto> Handle(UploadFileCommand request, CancellationToken cancellationToken)
    {
        // 2A. Authorization via Service Discovery
        var isAuthorized = await _userServiceClient.ValidateUserAsync(request.UserId, request.AuthToken);
        
        // 2B. Generate Business-Aligned Object Key
        var objectKey = CreateObjectKey(request, Guid.NewGuid());
        // Result: "users/01982c52-1b5b-7640-b2a3-bc85df45e9ff/avatar/a1b2c3d4-e5f6-7890-abcd-ef1234567890.png"
        
        // 2C. Store File via Infrastructure
        await _fileStorageService.UploadFileAsync(objectKey, request.File.Content, 
            new ContentType(request.File.ContentType), new FileSize(request.File.Size), cancellationToken);
        
        // 2D. Save Metadata & Publish Events
        var metadata = CreateFileMetadata(request, fileId, objectKey.Value);
        await _metadataRepository.SaveAsync(metadata, cancellationToken);
        await _eventPublisher.PublishAsync(new FileUploadedEvent(fileId, objectKey.Value, request.UserId), cancellationToken);
        
        return MapToResponseDto(metadata, objectKey);
    }
}

// 3. Infrastructure Layer - MinIO Storage
public class MinioFileStorageService : IFileStorageService
{
    public async Task<string> UploadFileAsync(ObjectKey objectKey, Stream content, ContentType contentType, FileSize fileSize, CancellationToken cancellationToken)
    {
        await _minioClient.PutObjectAsync(new PutObjectArgs()
            .WithBucket(_bucketName)              // "leadsheet-files" (from env)
            .WithObject(objectKey.Value)          // Full business path
            .WithStreamData(content)              // File stream
            .WithObjectSize(fileSize.Value)       // Content length
            .WithContentType(contentType.Value),  // "image/png"
            cancellationToken);
        return objectKey.Value;
    }
}
```

### Object Key (MinIO Path) Design
Follow scalable MinIO/S3 key naming conventions:

```csharp
// ✅ Correct: Shallow, business-aligned structure
"users/{userId}/avatar/{fileId}.{ext}"           // User avatars (replaceable)
"users/{userId}/audio/{fileId}.{ext}"            // User audio files
"users/{userId}/temp/{fileId}.{ext}"             // Temporary files (expire 1h)
"leadsheets/{leadsheetId}/main/{fileId}.pdf"     // Main leadsheet files
"leadsheets/{leadsheetId}/watermarked/{userId}/{fileId}.pdf"  // Watermarked copies
"products/{productId}/image/{fileId}.{ext}"      // Product images
"orders/{orderId}/delivery/{leadsheetId}/{fileId}.pdf"  // Order deliveries

// ❌ Wrong: Deep nesting, unclear purpose
"files/user_files/personal/2024/january/music/audio.mp3"
```

### Cross-Service File Operations

**When LeadService uploads a main score:**
```csharp
// LeadService calls FileStorageService
public class CreateLeadSheetHandler : IRequestHandler<CreateLeadSheetCommand, LeadSheetResponseDto>
{
    public async Task<LeadSheetResponseDto> Handle(CreateLeadSheetCommand request, CancellationToken cancellationToken)
    {
        // 1. Create leadsheet entity in LeadService
        var leadsheet = new LeadSheet(request.Title, request.UserId);
        await _leadsheetRepository.SaveAsync(leadsheet);
        
        // 2. Upload to FileStorageService with business context
        var uploadCommand = new UploadFileCommand
        {
            EntityType = "leadsheet",           // Service boundary
            EntityId = leadsheet.Id,            // Entity identifier
            Purpose = "main",                   // Main score file
            UserId = request.UserId,            // Owner
            File = request.ScoreFile
        };
        
        var fileResult = await _fileStorageClient.UploadAsync(uploadCommand);
        // Result: "leadsheets/550e8400-e29b-41d4-a716-446655440000/main/f6g7h8i9-j0k1-2345-fgh2-456789012345.pdf"
        
        // 3. Store file reference in leadsheet
        leadsheet.SetMainScoreFile(fileResult.FileId, fileResult.ObjectKey);
        await _leadsheetRepository.UpdateAsync(leadsheet);
        
        return LeadSheetMapper.ToResponseDto(leadsheet);
    }
}
```

**Complete MinIO Bucket Organization:**
```
leadsheet-files/
├── users/                                          # UserService boundary
│   ├── 01982c52-1b5b-7640-b2a3-bc85df45e9ff/
│   │   ├── avatar/
│   │   │   └── a1b2c3d4-e5f6-7890-abcd-ef1234567890.png
│   │   ├── audio/
│   │   │   └── b2c3d4e5-f6g7-8901-bcde-f12345678901.mp3
│   │   └── temp/
│   │       └── d4e5f6g7-h8i9-0123-def0-234567890123.tmp
│   
├── leadsheets/                                     # LeadService boundary
│   ├── 550e8400-e29b-41d4-a716-446655440000/
│   │   ├── main/
│   │   │   └── f6g7h8i9-j0k1-2345-fgh2-456789012345.pdf    # Original score
│   │   ├── watermarked/
│   │   │   ├── 01982c52-1b5b-7640-b2a3-bc85df45e9ff/       # User A's copy
│   │   │   │   └── g7h8i9j0-k1l2-3456-ghi3-567890123456.pdf
│   │   │   └── 02093c63-2c6c-8751-c3b4-cd96ef56f0aa/       # User B's copy
│   │   │       └── h8i9j0k1-l2m3-4567-hij4-678901234567.pdf
│   │   ├── audio/
│   │   │   └── i9j0k1l2-m3n4-5678-ijk5-789012345678.mp3    # Demo preview
│   │   └── processing/                                      # Temporary processing
│   │       └── k1l2m3n4-o5p6-7890-klm7-901234567890.tmp
│   
├── products/                                       # PaymentService boundary
│   ├── 770fa622-04bf-63f6-c938-668877662222/
│   │   ├── image/
│   │   │   └── n4o5p6q7-r8s9-0123-nop0-234567890123.jpg
│   │   └── description/
│   │       └── p6q7r8s9-t0u1-2345-pqr2-456789012345.pdf
│   
└── orders/                                         # OrderService boundary
    ├── 990fc844-26d1-85f8-e15a-88aa99884444/
    │   └── delivery/
    │       ├── 550e8400-e29b-41d4-a716-446655440000/       # Leadsheet A delivery
    │       │   └── r8s9t0u1-v2w3-4567-rst4-678901234567.pdf
    │       └── 660f9511-f3ae-52e5-b827-557766551111/       # Leadsheet B delivery
    │           └── s9t0u1v2-w3x4-5678-stu5-789012345678.pdf
```

### Domain-Driven File Management
Use rich domain models for file operations:

```csharp
// File entity with business context
public sealed class StoredFile
{
    public FileId Id { get; private set; }
    public ObjectKey ObjectKey { get; private set; }  // MinIO path
    public EntityReference EntityRef { get; private set; }  // What it belongs to
    public FilePurpose Purpose { get; private set; }  // avatar, main, temp, etc.
    public FileMetadata Metadata { get; private set; }
    public AccessPolicy AccessPolicy { get; private set; }
    
    // Domain methods
    public bool IsExpired() => Purpose.IsTemporary && ExpiresAt < DateTime.UtcNow;
    public bool CanBeReplacedBy(StoredFile newFile) => Purpose.IsReplaceable;
    public void MarkAsReplaced() => IsReplaced = true;
}

// Value objects for type safety
public sealed record EntityReference(EntityType Type, Guid Id);
public sealed record FilePurpose(string Value, bool IsReplaceable, bool IsTemporary, TimeSpan? ExpireAfter);
public sealed record ObjectKey(string Value) 
{
    public EntityReference ExtractEntityReference() => /* parse from key */;
    public string GetShardPrefix() => /* for scaling */;
}
```

### File Storage Boundaries
Respect microservice boundaries in file organization:

```csharp
// ✅ Service-specific file purposes with business context
public static class FilePurposes 
{
    // UserService boundary - User-owned files
    public static readonly FilePurpose Avatar = new("avatar", IsReplaceable: true, IsTemporary: false, null);
    public static readonly FilePurpose UserAudio = new("audio", IsReplaceable: true, IsTemporary: false, null);
    public static readonly FilePurpose TempUpload = new("temp", IsReplaceable: false, IsTemporary: true, TimeSpan.FromHours(1));
    
    // LeadService boundary - Leadsheet-related files
    public static readonly FilePurpose MainScore = new("main", IsReplaceable: false, IsTemporary: false, null);
    public static readonly FilePurpose WatermarkedCopy = new("watermarked", IsReplaceable: true, IsTemporary: false, null);
    public static readonly FilePurpose AudioPreview = new("audio", IsReplaceable: true, IsTemporary: false, null);
    public static readonly FilePurpose Processing = new("processing", IsReplaceable: false, IsTemporary: true, TimeSpan.FromHours(1));
    
    // PaymentService boundary - Product-related files
    public static readonly FilePurpose ProductImage = new("image", IsReplaceable: true, IsTemporary: false, null);
    public static readonly FilePurpose ProductDescription = new("description", IsReplaceable: true, IsTemporary: false, null);
    
    // OrderService boundary - Order-related files
    public static readonly FilePurpose DeliveryFile = new("delivery", IsReplaceable: false, IsTemporary: false, null);
}

// Object key generation based on service boundaries
private ObjectKey CreateServiceSpecificObjectKey(string entityType, Guid entityId, string purpose, Guid fileId, string extension)
{
    return entityType.ToLowerInvariant() switch
    {
        "user" => new ObjectKey($"users/{entityId}/{purpose}/{fileId}{extension}"),
        "leadsheet" => purpose switch
        {
            "watermarked" => new ObjectKey($"leadsheets/{entityId}/watermarked/{GetCurrentUserId()}/{fileId}{extension}"),
            _ => new ObjectKey($"leadsheets/{entityId}/{purpose}/{fileId}{extension}")
        },
        "product" => new ObjectKey($"products/{entityId}/{purpose}/{fileId}{extension}"),
        "order" => new ObjectKey($"orders/{entityId}/{purpose}/{GetLeadsheetId()}/{fileId}{extension}"),
        _ => new ObjectKey($"misc/{entityType}/{entityId}/{purpose}/{fileId}{extension}")
    };
}
```

### Event-Driven File Operations
Publish domain events for cross-service coordination:

```csharp
// Domain events with business meaning and cross-service coordination
public record UserAvatarUpdatedEvent(Guid UserId, ObjectKey NewAvatarKey, ObjectKey? PreviousAvatarKey);
public record LeadsheetMainFileUploadedEvent(Guid LeadsheetId, ObjectKey MainFileKey, Guid OwnerId);
public record LeadsheetWatermarkedEvent(Guid LeadsheetId, Guid UserId, ObjectKey WatermarkedFileKey);
public record OrderDeliveryFilesCreatedEvent(Guid OrderId, List<DeliveryFile> Files, Guid BuyerId);
public record ProductImageUpdatedEvent(Guid ProductId, ObjectKey NewImageKey, ObjectKey? OldImageKey);
public record FileExpiredEvent(ObjectKey ExpiredFileKey, EntityReference EntityRef);

// Event handlers coordinate cleanup and cross-service notifications
public class UserAvatarUpdatedEventHandler : INotificationHandler<UserAvatarUpdatedEvent>
{
    public async Task Handle(UserAvatarUpdatedEvent @event, CancellationToken cancellationToken)
    {
        // Cleanup old avatar if exists
        if (@event.PreviousAvatarKey != null)
            await _storageService.DeleteAsync(@event.PreviousAvatarKey);
            
        // Notify UserService of new avatar URL via service discovery
        var userServiceClient = _httpClientFactory.CreateClient(ServiceNames.UserService);
        await userServiceClient.PostAsync($"/api/users/{@event.UserId}/avatar-updated", 
            JsonContent.Create(new { AvatarKey = @event.NewAvatarKey.Value }));
    }
}

public class LeadsheetFileEventHandler : INotificationHandler<LeadsheetMainFileUploadedEvent>
{
    public async Task Handle(LeadsheetMainFileUploadedEvent @event, CancellationToken cancellationToken)
    {
        // Notify LeadService that main file is ready
        var leadServiceClient = _httpClientFactory.CreateClient(ServiceNames.LeadService);
        await leadServiceClient.PostAsync($"/api/leadsheets/{@event.LeadsheetId}/file-ready",
            JsonContent.Create(new { MainFileKey = @event.MainFileKey.Value }));
    }
}
```

### Service Communication Patterns for File Operations

**UserService → FileStorageService (Avatar Upload):**
```csharp
// UserService calls FileStorageService for avatar upload
public class UpdateUserAvatarHandler : IRequestHandler<UpdateUserAvatarCommand, UserResponseDto>
{
    public async Task<UserResponseDto> Handle(UpdateUserAvatarCommand request, CancellationToken cancellationToken)
    {
        // 1. Validate user exists
        var user = await _userRepository.GetByIdAsync(request.UserId);
        
        // 2. Upload avatar via FileStorageService
        var fileClient = _httpClientFactory.CreateClient(ServiceNames.FileStorageService);
        var uploadResult = await fileClient.PostAsync("/api/files/upload", new MultipartFormDataContent
        {
            { new StreamContent(request.AvatarFile.OpenReadStream()), "file", request.AvatarFile.FileName },
            { new StringContent(request.UserId.ToString()), "userId" },
            { new StringContent("avatar"), "purpose" },
            { new StringContent("user"), "entityType" },
            { new StringContent(request.UserId.ToString()), "entityId" }
        });
        
        var fileResponse = await uploadResult.Content.ReadFromJsonAsync<FileResponseDto>();
        
        // 3. Update user with new avatar reference
        user.UpdateAvatar(fileResponse.FileId, fileResponse.ObjectKey);
        await _userRepository.UpdateAsync(user);
        
        return UserMapper.ToResponseDto(user);
    }
}
```

**OrderService → FileStorageService (Delivery File Creation):**
```csharp
// OrderService creates watermarked delivery files for purchase
public class ProcessOrderHandler : IRequestHandler<ProcessOrderCommand, OrderResponseDto>
{
    public async Task<OrderResponseDto> Handle(ProcessOrderCommand request, CancellationToken cancellationToken)
    {
        // 1. Create order entity
        var order = new Order(request.UserId, request.Items);
        await _orderRepository.SaveAsync(order);
        
        // 2. For each leadsheet, create watermarked delivery file
        foreach (var item in request.Items.Where(i => i.Type == "leadsheet"))
        {
            var fileClient = _httpClientFactory.CreateClient(ServiceNames.FileStorageService);
            var watermarkResult = await fileClient.PostAsync("/api/files/create-watermarked", JsonContent.Create(new
            {
                SourceLeadsheetId = item.LeadsheetId,
                BuyerId = request.UserId,
                OrderId = order.Id,
                EntityType = "order",
                EntityId = order.Id,
                Purpose = "delivery",
                WatermarkText = $"Licensed to: {request.UserEmail}"
            }));
            
            var deliveryFile = await watermarkResult.Content.ReadFromJsonAsync<FileResponseDto>();
            order.AddDeliveryFile(item.LeadsheetId, deliveryFile.FileId, deliveryFile.ObjectKey);
        }
        
        await _orderRepository.UpdateAsync(order);
        return OrderMapper.ToResponseDto(order);
    }
}
```

## Quick Reference

- **Service Discovery**: `Shared.Infrastructure.Services.IServiceUriProvider`
- **Constants**: `Shared.Infrastructure.Constants.ServiceNames`
- **Local Scripts**: `devops/scripts/run-services-local.ps1`
- **Documentation Hub**: [`docs/INDEX.md`](../docs/INDEX.md) - Complete documentation index
- **Architecture Guide**: [`docs/ARCHITECTURE_OVERVIEW.md`](../docs/ARCHITECTURE_OVERVIEW.md)
- **Development Guide**: [`docs/guide/lead_sheet_ecommerce_dev_guide.md`](../docs/guide/lead_sheet_ecommerce_dev_guide.md)
- **Ports**: Dev(5041,5134,5240,5085,5141,5094) | Docker(8000,5000,5004,5001,5002,5003)
- **File Keys**: Follow shallow structure: `{entityType}/{entityId}/{purpose}/{fileId}.{ext}`
- **MinIO Bucket**: Single `leadsheet-files` bucket with organized prefixes

## 📚 **Documentation Structure**

This project maintains comprehensive documentation in the [`docs/`](../docs/) folder:

### **Core Documentation**
- [`docs/INDEX.md`](../docs/INDEX.md) - Documentation navigation hub
- [`docs/ARCHITECTURE_OVERVIEW.md`](../docs/ARCHITECTURE_OVERVIEW.md) - System architecture
- [`docs/guide/lead_sheet_ecommerce_dev_guide.md`](../docs/guide/lead_sheet_ecommerce_dev_guide.md) - Development workflows

### **Service-Specific Guides** ([`docs/services/`](../docs/services/))
- [`docs/services/FileStorageService/Integration-Guide.md`](../docs/services/FileStorageService/Integration-Guide.md) - Complete file operations guide
- [`docs/services/UserService/`](../docs/services/UserService/) - User management patterns
- [`docs/services/ApiGateway/`](../docs/services/ApiGateway/) - Gateway configuration

### **Integration Patterns** ([`docs/integration/`](../docs/integration/))
- [`docs/integration/Event-Driven-Architecture.md`](../docs/integration/Event-Driven-Architecture.md) - RabbitMQ messaging
- [`docs/integration/Cross-Service-Communication.md`](../docs/integration/Cross-Service-Communication.md) - HTTP communication
- [`docs/integration/File-Storage-Integration.md`](../docs/integration/File-Storage-Integration.md) - File operation workflows

### **Reference Material** ([`docs/reference/`](../docs/reference/))
- [`docs/reference/Constants-and-Configuration.md`](../docs/reference/Constants-and-Configuration.md) - System constants and config patterns
- [`docs/reference/API-Endpoints.md`](../docs/reference/API-Endpoints.md) - Complete API reference
- [`docs/reference/Event-Catalog.md`](../docs/reference/Event-Catalog.md) - Domain and integration events

### **Operations** ([`docs/operations/`](../docs/operations/))
- [`docs/operations/Deployment-Guide.md`](../docs/operations/Deployment-Guide.md) - Production deployment
- [`docs/operations/Monitoring-Logging.md`](../docs/operations/Monitoring-Logging.md) - Observability
- [`docs/operations/Database-Management.md`](../docs/operations/Database-Management.md) - Database operations

**Documentation Philosophy**: All documentation is living, maintained alongside code changes, and provides practical implementation examples following these coding instructions.

### FileStorageService Integration Checklist

**When integrating FileStorageService with other services:**

1. **Use Service Discovery**: Always use `IServiceUriProvider` and `ServiceNames` constants
2. **Follow Object Key Pattern**: `{entityType}/{entityId}/{purpose}/{fileId}.{ext}`
3. **Specify Business Context**: Include `EntityType`, `EntityId`, and `Purpose` in requests
4. **Handle Events**: Subscribe to file-related domain events for coordination
5. **Respect Boundaries**: Each service manages files within its entity context
6. **Use Type Safety**: Leverage domain value objects (`ObjectKey`, `FilePurpose`, etc.)
7. **Authorization**: Always validate user permissions before file operations
8. **Cross-Service Calls**: Use HttpClient with service discovery for file operations
9. **NOTE**: When updating user info, only send avatar file update to FileStorageService if a new avatar is provided. Track avatar change status in UserService to avoid redundant file operations and event publishing.

**Common Integration Patterns:**
- **User Avatar**: `UserService` → `FileStorageService` (avatar upload/update)
- **Leadsheet Files**: `LeadService` → `FileStorageService` (main score, audio preview)
- **Order Delivery**: `OrderService` → `FileStorageService` (watermarked file creation)
- **Product Images**: `PaymentService` → `FileStorageService` (product image management)

**File Lifecycle Events:**
- `FileUploadedEvent` → Notify owning service of successful upload
- `FileDeletedEvent` → Cleanup references in owning service
- `FileExpiredEvent` → Remove temporary files and update metadata
- `FileWatermarkedEvent` → Update delivery status in OrderService
