# Constants and Configuration Reference

Comprehensive reference for system constants, configuration patterns, and cross-service coordination in the LeadSheet E-commerce platform.

## 📋 **Overview**

This document catalogs all constants, configuration patterns, and shared values used across the microservices architecture, following the coding instructions for maintainable and type-safe development.

## 🏗️ **File Constants and Service Boundaries**

### **UserService File Constants**

Located: `UserService.Application.Constants.FileConstants`

```csharp
public static class FileConstants
{
    public static class EntityTypes
    {
        public const string User = "user";
    }

    public static class UserFilePurposes
    {
        public const string Avatar = "avatar";
        public const string Audio = "audio";
        public const string Temp = "temp";
        
        public static readonly HashSet<string> AllUserPurposes = new(StringComparer.OrdinalIgnoreCase)
        {
            Avatar, Audio, Temp
        };
    }

    // Cross-service awareness for integration patterns
    public static class LeadServiceFilePurposes
    {
        public const string Main = "main";
        public const string Watermarked = "watermarked";
        public const string AudioPreview = "audio";
        public const string Processing = "processing";
    }

    public static class ServiceBoundaries
    {
        public static bool ShouldProcessInUserService(string? entityType, string? purpose)
        {
            return !string.IsNullOrEmpty(entityType) && 
                   !string.IsNullOrEmpty(purpose) &&
                   string.Equals(entityType, EntityTypes.User, StringComparison.OrdinalIgnoreCase) &&
                   UserFilePurposes.AllUserPurposes.Contains(purpose);
        }
    }
}
```

### **Cross-Service File Purpose Mapping**

| Service | Entity Type | Purposes | Object Key Pattern |
|---------|-------------|----------|-------------------|
| **UserService** | `user` | `avatar`, `audio`, `temp` | `users/{userId}/{purpose}/{fileId}.{ext}` |
| **LeadService** | `leadsheet` | `main`, `watermarked`, `audio`, `processing` | `leadsheets/{leadsheetId}/{purpose}/{fileId}.{ext}` |
| **PaymentService** | `product` | `image`, `description` | `products/{productId}/{purpose}/{fileId}.{ext}` |
| **OrderService** | `order` | `delivery` | `orders/{orderId}/delivery/{leadsheetId}/{fileId}.{ext}` |

## ⚙️ **Configuration Patterns**

### **Double-Indirection Pattern**

Following the coding instructions critical pattern:

```json
// appsettings.json (contains KEYS, not values)
{
  "RabbitMQ": {
    "Host": "RABBITMQ_HOST",
    "Port": "RABBITMQ_PORT",
    "Username": "RABBITMQ_USERNAME", 
    "Password": "RABBITMQ_PASSWORD",
    "VirtualHost": "RABBITMQ_VIRTUALHOST",
    "Exchange": "RABBITMQ_EXCHANGE"
  },
  "FileStorage": {
    "MinIOEndpoint": "MINIO_ENDPOINT",
    "AccessKey": "MINIO_ACCESS_KEY",
    "SecretKey": "MINIO_SECRET_KEY",
    "BucketName": "MINIO_BUCKET_NAME"
  }
}
```

```bash
# .env.local (contains actual VALUES)
RABBITMQ_HOST=localhost
RABBITMQ_PORT=5672
RABBITMQ_USERNAME=admin
RABBITMQ_PASSWORD=admin@123
RABBITMQ_VIRTUALHOST=/
RABBITMQ_EXCHANGE=filestorage.events

MINIO_ENDPOINT=localhost:9000
MINIO_ACCESS_KEY=minioadmin
MINIO_SECRET_KEY=minioadmin
MINIO_BUCKET_NAME=leadsheet-files
```

### **Configuration Helper Pattern**

```csharp
public static string GetConfigValue(IConfiguration configuration, string? configValue, string defaultValue)
{
    if (string.IsNullOrEmpty(configValue))
        return defaultValue;

    // If the config value looks like a key (uppercase), try to resolve it
    if (configValue.All(char.IsUpper) || configValue.Contains("_"))
    {
        // Double-indirection: configValue is a key to another config value
        return configuration[configValue] ?? defaultValue;
    }
    else
    {
        // Direct value (Development mode)
        return configValue;
    }
}
```

## 🔗 **Service Communication Constants**

### **Service Names and Ports**

Located: `Shared.Infrastructure.Constants.ServiceNames`

```csharp
public static class ServiceNames
{
    public const string ApiGateway = "ApiGateway";
    public const string UserService = "UserService";
    public const string FileStorageService = "FileStorageService";
    public const string LeadService = "LeadService";
    public const string PaymentService = "PaymentService";
    public const string OrderService = "OrderService";
}

public static class ServicePorts
{
    // Development ports (launchSettings.json)
    public const int ApiGateway = 5041;
    public const int UserService = 5134;
    public const int FileStorageService = 5240;
    public const int LeadService = 5085;
    public const int PaymentService = 5141;
    public const int OrderService = 5094;
    
    // Docker container ports
    public static class Docker
    {
        public const int ApiGateway = 8000;
        public const int UserService = 5000;
        public const int FileStorageService = 5004;
        public const int LeadService = 5001;
        public const int PaymentService = 5002;
        public const int OrderService = 5003;
    }
}
```

## 📨 **Event Constants and Patterns**

### **RabbitMQ Configuration**

```csharp
public class RabbitMQOptions
{
    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";
    public string ExchangeName { get; set; } = "filestorage.events";
    public string QueueName { get; set; } = "userservice.file.uploaded";
}
```

### **Integration Event Patterns**

```csharp
// FileStorageService → All Services
public class FileUploadedIntegrationEvent
{
    [JsonPropertyName("fileId")]
    public Guid FileId { get; set; }
    
    [JsonPropertyName("objectKey")]
    public string ObjectKey { get; set; } = string.Empty;
    
    [JsonPropertyName("ownerId")]
    public Guid OwnerId { get; set; }
    
    [JsonPropertyName("uploadedAt")]
    public DateTime UploadedAt { get; set; }
    
    [JsonPropertyName("purpose")]
    public string Purpose { get; set; } = string.Empty;
    
    [JsonPropertyName("entityType")]
    public string EntityType { get; set; } = string.Empty;
    
    [JsonPropertyName("entityId")]
    public Guid EntityId { get; set; }
    
    // Computed property for domain logic
    public Guid UserId => OwnerId;
}
```

### **Exchange and Queue Naming Conventions**

| Pattern | Example | Purpose |
|---------|---------|---------|
| **Exchange** | `{domain}.events` | `filestorage.events`, `payment.events` |
| **Queue** | `{service}.{domain}.{action}` | `userservice.file.uploaded` |
| **Routing Key** | `{entity}.{action}` | `file.uploaded`, `user.created` |

## 🗄️ **Database Constants**

### **Connection String Patterns**

Following PostgresConnectionStringBuilder pattern:

```csharp
public static class DatabaseConstants
{
    public static class ConnectionStrings
    {
        public const string UserDb = "UserDbContext";
        public const string FileStorageDb = "FileStorageDbContext";
        public const string LeadDb = "LeadDbContext";
        public const string PaymentDb = "PaymentDbContext";
        public const string OrderDb = "OrderDbContext";
    }
    
    public static class DatabaseNames
    {
        public const string UserService = "leadsheet_users";
        public const string FileStorageService = "leadsheet_files";
        public const string LeadService = "leadsheet_leads";
        public const string PaymentService = "leadsheet_payments";
        public const string OrderService = "leadsheet_orders";
    }
}
```

## 🏷️ **Domain Constants**

### **User-Related Constants**

```csharp
public static class UserConstants
{
    public static class Roles
    {
        public const string Member = "Member";
        public const string Composer = "Composer";
        public const string Seller = "Seller";
        public const string Publisher = "Publisher";
        public const string Admin = "Admin";
    }
    
    public static class UserTypes
    {
        public const string Customer = "Customer";
        public const string Business = "Business";
        public const string Internal = "Internal";
    }
    
    public static class ProfileFields
    {
        public const string Avatar = "Avatar";
        public const string Bio = "Bio";
        public const string Website = "Website";
    }
}
```

### **File-Related Domain Constants**

```csharp
public static class FileMetadataConstants
{
    public static class ContentTypes
    {
        public const string ImagePng = "image/png";
        public const string ImageJpeg = "image/jpeg";
        public const string ImageWebp = "image/webp";
        public const string AudioMp3 = "audio/mpeg";
        public const string ApplicationPdf = "application/pdf";
    }
    
    public static class SizeLimits
    {
        public const long AvatarMaxSize = 5 * 1024 * 1024; // 5MB
        public const long AudioMaxSize = 50 * 1024 * 1024; // 50MB
        public const long DocumentMaxSize = 10 * 1024 * 1024; // 10MB
    }
    
    public static class ExpirationPolicies
    {
        public static readonly TimeSpan TempFiles = TimeSpan.FromHours(1);
        public static readonly TimeSpan ProcessingFiles = TimeSpan.FromHours(24);
    }
}
```

## 🔧 **Environment-Specific Constants**

### **Environment Detection**

```csharp
public static class EnvironmentConstants
{
    public const string Development = "Development";
    public const string Staging = "Staging";
    public const string Production = "Production";
    public const string Docker = "Docker";
    
    public static bool IsDockerEnvironment =>
        Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true" ||
        Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == Docker;
        
    public static bool IsLocalDevelopment =>
        Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == Development;
}
```

### **Feature Flags**

```csharp
public static class FeatureFlags
{
    public const string EnableFileUpload = "ENABLE_FILE_UPLOAD";
    public const string EnableEmailNotifications = "ENABLE_EMAIL_NOTIFICATIONS";
    public const string EnableAuditLogging = "ENABLE_AUDIT_LOGGING";
    public const string EnableCaching = "ENABLE_CACHING";
}
```

## 📊 **Validation Constants**

### **Business Rules**

```csharp
public static class ValidationConstants
{
    public static class User
    {
        public const int EmailMaxLength = 320;
        public const int FirstNameMaxLength = 50;
        public const int LastNameMaxLength = 50;
        public const int DisplayNameMaxLength = 100;
    }
    
    public static class File
    {
        public const int FileNameMaxLength = 255;
        public const int ObjectKeyMaxLength = 1024;
        public const int PurposeMaxLength = 50;
    }
    
    public static class Patterns
    {
        public const string EmailRegex = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
        public const string ObjectKeyRegex = @"^[a-zA-Z0-9\-\./]+$";
    }
}
```

## 🔄 **Usage Patterns**

### **Constant Usage in Business Logic**

```csharp
// ✅ Using constants for type safety and maintainability
if (string.Equals(eventData.EntityType, FileConstants.EntityTypes.User, StringComparison.OrdinalIgnoreCase) && 
    string.Equals(eventData.Purpose, FileConstants.UserFilePurposes.Avatar, StringComparison.OrdinalIgnoreCase))
{
    // Process user avatar upload
}

// ✅ Using service boundaries for clean validation
if (FileConstants.ServiceBoundaries.ShouldProcessInUserService(eventData.EntityType, eventData.Purpose))
{
    // Process within UserService boundary
}
```

### **Configuration Usage**

```csharp
// ✅ Using double-indirection pattern
services.Configure<RabbitMQOptions>(options =>
{
    var hostKey = configuration["RabbitMQ:Host"];
    options.HostName = GetConfigValue(configuration, hostKey, "localhost");
    options.ExchangeName = "filestorage.events";
});
```

## 🚨 **Anti-Patterns to Avoid**

### **❌ Hardcoded Values**
```csharp
// ❌ Wrong: Hardcoded strings
if (eventData.EntityType == "user" && eventData.Purpose == "avatar")

// ✅ Correct: Using constants
if (string.Equals(eventData.EntityType, FileConstants.EntityTypes.User, StringComparison.OrdinalIgnoreCase))
```

### **❌ Magic Numbers**
```csharp
// ❌ Wrong: Magic numbers
if (fileSize > 5242880) // What is this number?

// ✅ Correct: Named constants
if (fileSize > FileMetadataConstants.SizeLimits.AvatarMaxSize)
```

### **❌ Direct Configuration Values**
```json
// ❌ Wrong: Direct values in appsettings.json
{
  "RabbitMQ": {
    "Host": "localhost"
  }
}

// ✅ Correct: Double-indirection pattern
{
  "RabbitMQ": {
    "Host": "RABBITMQ_HOST"
  }
}
```

## 🔗 **Related Documentation**

- [FileStorageService Integration](../services/FileStorageService/Integration-Guide.md) - File operation patterns
- [Event-Driven Architecture](../integration/Event-Driven-Architecture.md) - Messaging constants
- [Coding Instructions](../../.github/copilot-instructions.md) - Development patterns
