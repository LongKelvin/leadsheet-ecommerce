# FileStorageService Integration Guide

Complete guide for integrating with FileStorageService following the LeadSheet E-commerce architecture patterns.

## 📋 **Overview**

FileStorageService provides centralized file management for the LeadSheet E-commerce platform using:
- **MinIO S3-compatible storage** for scalable file operations
- **Event-driven coordination** via RabbitMQ for cross-service notifications
- **Business-aligned object keys** following service boundary patterns
- **Domain-driven file management** with rich business context

## 🏗️ **Architecture Patterns**

### **Service Boundary Responsibilities**

Each service manages files within its business domain:

```
UserService          → users/{userId}/avatar|audio|temp/
LeadService          → leadsheets/{leadsheetId}/main|watermarked|audio|processing/
PaymentService       → products/{productId}/image|description/
OrderService         → orders/{orderId}/delivery/{leadsheetId}/
```

### **Integration Flow**

```mermaid
sequenceDiagram
    participant US as UserService
    participant FS as FileStorageService
    participant MQ as RabbitMQ
    participant MinIO
    
    US->>FS: POST /api/files/upload (multipart)
    FS->>MinIO: Store file with business key
    FS->>MQ: Publish FileUploadedEvent
    MQ->>US: Consume event (filtered)
    US->>US: Update user profile with file reference
```

## 🛠️ **Implementation Patterns**

### **1. Upload Request (UserService → FileStorageService)**

Following the coding instructions pattern for UpdateUserProfileImage:

```csharp
public class UpdateUserProfileImageHandler : IRequestHandler<UpdateUserProfileImageCommand, Result<string>>
{
    public async Task<Result<string>> Handle(UpdateUserProfileImageCommand request, CancellationToken cancellationToken)
    {
        // 1. Validate user and file
        var user = await _userRepository.GetByIdAsync(request.UserId);
        if (user == null) return Result<string>.Failure("User not found");

        // 2. Prepare FileStorageService request
        var fileStorageClient = _httpClientFactory.CreateClient(ServiceNames.FileStorageService);
        
        using var content = new MultipartFormDataContent();
        content.Add(new StreamContent(request.ImageFile.OpenReadStream()), "file", request.ImageFile.FileName);
        content.Add(new StringContent(request.UserId.ToString()), "userId");
        content.Add(new StringContent(FileConstants.UserFilePurposes.Avatar), "purpose");
        content.Add(new StringContent(FileConstants.EntityTypes.User), "entityType");
        content.Add(new StringContent(request.UserId.ToString()), "entityId");

        // 3. Upload to FileStorageService
        var response = await fileStorageClient.PostAsync("/api/files/upload", content, cancellationToken);
        var fileResponse = await response.Content.ReadFromJsonAsync<FileResponseDto>(cancellationToken: cancellationToken);

        return Result<string>.Success(fileResponse.ObjectKey, "Profile image upload successful. Processing...");
    }
}
```

### **2. Event Consumption (FileStorageService → UserService)**

Following the constants pattern for clean event filtering:

```csharp
public class FileUploadedEventConsumer : BackgroundService
{
    private static bool IsUserRelatedFile(FileUploadedIntegrationEvent @event)
    {
        return FileConstants.ServiceBoundaries.ShouldProcessInUserService(@event.EntityType, @event.Purpose) &&
               @event.UserId != Guid.Empty;
    }

    // Event processing with proper error handling and acknowledgment
    consumer.ReceivedAsync += async (model, ea) =>
    {
        var integrationEvent = JsonSerializer.Deserialize<FileUploadedIntegrationEvent>(message, jsonOptions);
        
        if (IsUserRelatedFile(integrationEvent))
        {
            using var scope = _serviceProvider.CreateScope();
            var handler = scope.ServiceProvider.GetRequiredService<FileUploadedIntegrationEventHandler>();
            await handler.HandleAsync(integrationEvent);
            await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
        }
    };
}
```

### **3. Business Logic Update (Event Handler)**

```csharp
public class FileUploadedIntegrationEventHandler
{
    public async Task HandleAsync(FileUploadedIntegrationEvent eventData, CancellationToken cancellationToken = default)
    {
        if (!string.Equals(eventData.EntityType, FileConstants.EntityTypes.User, StringComparison.OrdinalIgnoreCase) || 
            !string.Equals(eventData.Purpose, FileConstants.UserFilePurposes.Avatar, StringComparison.OrdinalIgnoreCase))
        {
            return; // Not a user avatar event
        }

        var user = await _userRepository.GetUserByIdAsync(eventData.UserId, u => u.Profile!);
        if (user?.Profile != null)
        {
            // Confirm avatar upload and update profile
            user.Profile.ConfirmAvatarUpload(eventData.FileId, eventData.ObjectKey);
            await _userRepository.UpdateAsync(user);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
```

## 🔧 **Configuration Patterns**

### **RabbitMQ Event Configuration**

Following the double-indirection pattern:

```json
// appsettings.json
{
  "RabbitMQ": {
    "Host": "RABBITMQ_HOST",
    "Port": "RABBITMQ_PORT",
    "Username": "RABBITMQ_USERNAME",
    "Password": "RABBITMQ_PASSWORD",
    "Exchange": "RABBITMQ_EXCHANGE"
  }
}
```

```csharp
// MessagingExtensions.cs
services.Configure<RabbitMQOptions>(options =>
{
    options.HostName = GetConfigValue(configuration, configuration["RabbitMQ:Host"], "localhost");
    options.ExchangeName = "filestorage.events";  // Consistent across services
    options.QueueName = "userservice.file.uploaded";  // Service-specific queue
});
```

## 📊 **Object Key Patterns**

### **Business-Aligned Structure**

```
leadsheet-files/
├── users/{userId}/
│   ├── avatar/{fileId}.{ext}     # Replaceable profile images
│   ├── audio/{fileId}.{ext}      # User audio uploads
│   └── temp/{fileId}.{ext}       # Temporary files (1h expiry)
├── leadsheets/{leadsheetId}/
│   ├── main/{fileId}.pdf         # Original scores
│   ├── watermarked/{userId}/{fileId}.pdf  # Per-user watermarked copies
│   └── audio/{fileId}.mp3        # Audio previews
└── orders/{orderId}/delivery/{leadsheetId}/{fileId}.pdf  # Purchase deliveries
```

### **Key Generation Logic**

```csharp
private ObjectKey CreateServiceSpecificObjectKey(string entityType, Guid entityId, string purpose, Guid fileId, string extension)
{
    return entityType.ToLowerInvariant() switch
    {
        FileConstants.EntityTypes.User => new ObjectKey($"users/{entityId}/{purpose}/{fileId}{extension}"),
        "leadsheet" => purpose switch
        {
            "watermarked" => new ObjectKey($"leadsheets/{entityId}/watermarked/{GetCurrentUserId()}/{fileId}{extension}"),
            _ => new ObjectKey($"leadsheets/{entityId}/{purpose}/{fileId}{extension}")
        },
        _ => new ObjectKey($"misc/{entityType}/{entityId}/{purpose}/{fileId}{extension}")
    };
}
```

## 🔄 **Event-Driven Coordination**

### **Domain Events Published**

```csharp
// FileStorageService publishes
public record FileUploadedEvent(
    Guid FileId,
    string ObjectKey,
    Guid OwnerId,         // Maps to UserId in consuming services
    DateTime UploadedAt,
    string Purpose,
    string EntityType,
    Guid EntityId
);

// UserService may publish for cross-service coordination
public record UserAvatarUpdatedEvent(Guid UserId, string NewAvatarKey, string? PreviousAvatarKey);
```

### **Event Processing Strategy**

- **Fanout Exchange**: `filestorage.events` broadcasts to all interested services
- **Service-Specific Queues**: Each service maintains its own queue for filtering
- **Business Logic Filtering**: Only process events within service boundary
- **Idempotent Handlers**: Safe to replay events during failures

## 🧪 **Testing Patterns**

### **Integration Testing**

```csharp
[Fact]
public async Task UploadUserAvatar_ShouldPublishEventAndUpdateProfile()
{
    // Arrange
    var user = await CreateTestUser();
    var fileContent = CreateTestImageFile();
    
    // Act
    var uploadResult = await UploadFile(user.Id, FileConstants.UserFilePurposes.Avatar, fileContent);
    await WaitForEventProcessing();
    
    // Assert
    var updatedUser = await GetUser(user.Id);
    updatedUser.Profile.AvatarUrl.Should().Contain(uploadResult.ObjectKey);
}
```

## 🚨 **Common Integration Issues**

### **1. Property Name Mismatches**
**Problem**: FileStorageService publishes `OwnerId` but UserService expects `UserId`
**Solution**: Use `JsonPropertyName` attributes for proper mapping

### **2. Event Filtering Issues**
**Problem**: Processing events from other service boundaries
**Solution**: Use `FileConstants.ServiceBoundaries.ShouldProcessInUserService()`

### **3. Connection Issues**
**Problem**: RabbitMQ authentication failures
**Solution**: Verify double-indirection configuration and infrastructure startup

## 📋 **Integration Checklist**

### **For New Service Integration:**

- [ ] Define service-specific file purposes in constants
- [ ] Implement HttpClient with service discovery
- [ ] Configure RabbitMQ with proper exchange/queue binding
- [ ] Create event handlers with business logic filtering
- [ ] Test end-to-end file upload and event processing
- [ ] Document object key patterns for the service
- [ ] Add monitoring and error handling

### **For Adding New File Types:**

- [ ] Add new purpose constant to `FileConstants`
- [ ] Update `ServiceBoundaries.ShouldProcessInUserService()`
- [ ] Implement domain logic for the new file type
- [ ] Add validation rules and business constraints
- [ ] Update event handlers to process new purpose
- [ ] Add tests for the new file type workflow

## 🔗 **Related Documentation**

- [Event-Driven Architecture](../integration/Event-Driven-Architecture.md) - RabbitMQ patterns
- [Cross-Service Communication](../integration/Cross-Service-Communication.md) - HttpClient configuration
- [Constants and Configuration](../reference/Constants-and-Configuration.md) - System constants
- [UserService Documentation](../services/UserService/) - User management patterns
