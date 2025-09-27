# UpdateUserProfileImage Feature Implementation

This document provides a complete overview of the implemented UpdateUserProfileImage feature that integrates UserService with FileStorageService using event-driven architecture.

## Architecture Overview

The feature follows a microservice architecture with event-driven communication:

1. **User Service** - Handles user profile management and coordinates the image upload
2. **File Storage Service** - Manages file upload, storage, and publishes completion events
3. **RabbitMQ** - Message broker for event-driven communication between services

## Implementation Structure

### 1. Command & Handler Pattern (CQRS)

#### UpdateUserProfileImageCommand.cs
- **Location**: `UserService.Application/Features/Users/Commands/`
- **Purpose**: Command for profile image upload with validation
- **Features**:
  - File validation (JPEG, PNG, GIF, WebP)
  - 5MB size limit enforcement
  - Authorization token support
  - Validation attributes

#### UpdateUserProfileImageCommandHandler.cs
- **Location**: `UserService.Application/Features/Users/Handlers/`
- **Purpose**: Handles the profile image upload workflow
- **Responsibilities**:
  - User validation
  - File upload to FileStorageService via HTTP
  - Temporary profile URL storage
  - Error handling with comprehensive logging

### 2. Event-Driven Integration

#### FileUploadedIntegrationEvent.cs
- **Location**: `UserService.Application/Events/IntegrationEvents/`
- **Purpose**: Integration event model for cross-service communication
- **Enhanced Fields**: EntityType, EntityId, Purpose for precise routing

#### FileUploadedIntegrationEventHandler.cs
- **Location**: `UserService.Application/Events/Handlers/`
- **Purpose**: Processes file upload completion events
- **Features**:
  - Avatar-specific event filtering
  - Profile URL finalization
  - Cross-service event publishing

### 3. Messaging Infrastructure

#### RabbitMQMessagePublisher.cs
- **Location**: `UserService.Infrastructure/Messaging/`
- **Purpose**: RabbitMQ implementation for publishing integration events
- **Features**:
  - Configuration-driven connection
  - Persistent message delivery
  - Connection recovery
  - Structured logging

#### FileUploadedEventConsumer.cs
- **Location**: `UserService.Infrastructure/Messaging/`
- **Purpose**: Background service consuming FileStorageService events
- **Features**:
  - Automatic message acknowledgment
  - Error handling with requeue
  - Scoped dependency injection
  - Graceful shutdown

### 4. API Layer

#### UserController.cs - UpdateProfileImage Endpoint
- **Route**: `POST /api/users/profile/image`
- **Features**:
  - JWT authorization required
  - File upload handling
  - Command dispatching via MediatR
  - RESTful response structure

## Configuration

### 1. AppSettings Configuration

#### appsettings.json
```json
{
  "RabbitMQ": {
    "Host": "RABBITMQ_HOST",
    "Port": "RABBITMQ_PORT", 
    "Username": "RABBITMQ_USERNAME",
    "Password": "RABBITMQ_PASSWORD",
    "VirtualHost": "RABBITMQ_VIRTUAL_HOST"
  },
  "FileStorageService": {
    "BaseUrl": "FILESTORAGE_SERVICE_URL",
    "ServiceToken": "FILESTORAGE_SERVICE_TOKEN"
  }
}
```

#### appsettings.Development.json
```json
{
  "RabbitMQ": {
    "Host": "localhost",
    "Port": "5672",
    "Username": "guest", 
    "Password": "guest",
    "VirtualHost": "/"
  },
  "FileStorageService": {
    "BaseUrl": "https://localhost:5240",
    "ServiceToken": "dev-service-token-123"
  }
}
```

### 2. Dependency Injection (DependencyInjection.cs)

```csharp
// Event handlers
services.AddScoped<FileUploadedIntegrationEventHandler>();

// Messaging services  
services.AddSingleton<IMessagePublisher, RabbitMQMessagePublisher>();

// Background services
services.AddHostedService<FileUploadedEventConsumer>();

// HttpClient for FileStorageService
services.AddHttpClient("FileStorageService", (serviceProvider, client) => {
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var baseUrl = configuration["FileStorageService:BaseUrl"] ?? "http://localhost:5240";
    var serviceToken = configuration["FileStorageService:ServiceToken"];
    
    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.Add("User-Agent", "UserService/1.0");
    
    if (!string.IsNullOrEmpty(serviceToken))
    {
        client.DefaultRequestHeaders.Add("Authorization", $"Bearer {serviceToken}");
    }
});
```

## Workflow Documentation

### Complete End-to-End Workflow

1. **API Request**
   - User sends POST request to `/api/users/profile/image`
   - JWT token validates user authorization
   - File validation (type, size) occurs

2. **Command Processing**
   - `UpdateUserProfileImageCommand` created with file and user context
   - `UpdateUserProfileImageCommandHandler` processes the command
   - User existence validated via UserRepository

3. **File Storage Integration**
   - HTTP request sent to FileStorageService `/api/files/upload`
   - File uploaded with business context (EntityType: "user", Purpose: "avatar")
   - Temporary profile image URL stored in user entity

4. **Event-Driven Completion**
   - FileStorageService publishes `FileUploadedIntegrationEvent` to RabbitMQ
   - `FileUploadedEventConsumer` receives and processes the event
   - `FileUploadedIntegrationEventHandler` filters for avatar-specific events
   - Final profile image URL updated in user entity
   - `UserProfileImageUpdatedEvent` published for other services

### Error Handling Strategy

- **File Validation**: Early validation with descriptive error messages
- **Service Communication**: HTTP client retry policies and timeout handling  
- **Event Processing**: Message requeue on processing failures
- **Logging**: Comprehensive structured logging throughout the workflow
- **Cleanup**: Temporary references cleaned up on successful completion

## Testing Endpoints

### Upload Profile Image
```http
POST https://localhost:5134/api/users/profile/image
Authorization: Bearer {jwt_token}
Content-Type: multipart/form-data

file: {image_file}
```

### Expected Response
```json
{
  "success": true,
  "data": "https://localhost:5240/api/files/download/{fileId}",
  "message": "Profile image uploaded successfully"
}
```

## Dependencies

### NuGet Packages Added
- `RabbitMQ.Client` v7.0.0 (UserService.Infrastructure)

### Service Dependencies  
- FileStorageService (HTTP integration)
- RabbitMQ (Event messaging)
- PostgreSQL (User data persistence)
- MinIO (File storage via FileStorageService)

## Security Considerations

- JWT token validation for user authorization
- Service-to-service authentication via bearer tokens
- File type validation to prevent malicious uploads
- File size limits to prevent DoS attacks
- Temporary URL cleanup to prevent data leaks

## Scalability Features

- Asynchronous event processing
- Connection pooling for HTTP clients
- Message durability and persistence
- Background service for non-blocking event consumption
- Horizontal scaling support via stateless design

This implementation provides a robust, scalable, and maintainable solution for user profile image management with proper separation of concerns and event-driven architecture.
