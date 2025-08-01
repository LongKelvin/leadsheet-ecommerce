# Event-Driven Architecture

Comprehensive guide to the event-driven messaging patterns used in the LeadSheet E-commerce platform using RabbitMQ.

## 📋 **Overview**

The LeadSheet E-commerce platform uses **event-driven architecture** to coordinate between microservices, ensuring loose coupling and eventual consistency across service boundaries.

## 🏗️ **Architecture Pattern**

```mermaid
graph TB
    subgraph "Services"
        US[UserService]
        FS[FileStorageService]
        LS[LeadService]
        PS[PaymentService]
        OS[OrderService]
    end
    
    subgraph "RabbitMQ Message Broker"
        EX1[filestorage.events]
        EX2[user.events]
        EX3[payment.events]
        
        Q1[userservice.file.uploaded]
        Q2[leadservice.file.uploaded]
        Q3[orderservice.payment.completed]
    end
    
    FS --> EX1
    EX1 --> Q1
    EX1 --> Q2
    Q1 --> US
    Q2 --> LS
    
    US --> EX2
    PS --> EX3
    EX3 --> Q3
    Q3 --> OS
```

## 🔧 **RabbitMQ Configuration Pattern**

### **Double-Indirection Configuration**

Following the coding instructions critical pattern:

```json
// appsettings.json (KEYS only)
{
  "RabbitMQ": {
    "Host": "RABBITMQ_HOST",
    "Port": "RABBITMQ_PORT",
    "Username": "RABBITMQ_USERNAME",
    "Password": "RABBITMQ_PASSWORD",
    "VirtualHost": "RABBITMQ_VIRTUALHOST",
    "Exchange": "RABBITMQ_EXCHANGE"
  }
}
```

```bash
# .env.local (actual VALUES)
RABBITMQ_HOST=localhost
RABBITMQ_PORT=5672
RABBITMQ_USERNAME=admin
RABBITMQ_PASSWORD=admin@123
RABBITMQ_VIRTUALHOST=/
RABBITMQ_EXCHANGE=filestorage.events
```

### **RabbitMQ Options Pattern**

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

## 📨 **Event Patterns**

### **Integration Event Structure**

```csharp
// Base pattern for all integration events
public abstract class IntegrationEvent
{
    [JsonPropertyName("eventId")]
    public Guid EventId { get; set; } = Guid.NewGuid();
    
    [JsonPropertyName("occurredAt")]
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
    
    [JsonPropertyName("eventType")]
    public string EventType { get; set; } = string.Empty;
}

// File upload completion event
public class FileUploadedIntegrationEvent : IntegrationEvent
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
}
```

## 🔄 **Exchange and Queue Design**

### **Exchange Patterns**

| Exchange | Type | Purpose | Producers | Consumers |
|----------|------|---------|-----------|-----------|
| `filestorage.events` | Fanout | File operation notifications | FileStorageService | UserService, LeadService, OrderService |
| `user.events` | Topic | User lifecycle events | UserService | All services |
| `payment.events` | Topic | Payment processing | PaymentService | OrderService, UserService |
| `order.events` | Topic | Order lifecycle | OrderService | PaymentService, LeadService |

### **Queue Naming Convention**

Pattern: `{service}.{domain}.{action}`

```
userservice.file.uploaded          # UserService processes file events
leadservice.file.uploaded          # LeadService processes file events  
orderservice.payment.completed     # OrderService processes payment events
userservice.order.created          # UserService processes order events
```

## 🛠️ **Publisher Implementation**

### **Event Publisher Pattern**

```csharp
public class RabbitMQEventPublisher : IEventPublisher, IDisposable
{
    private readonly RabbitMQOptions _options;
    private readonly IConnection? _connection;
    private readonly IChannel? _channel;
    private readonly ILogger<RabbitMQEventPublisher> _logger;

    public async Task PublishAsync<T>(T @event, string? routingKey = null, CancellationToken cancellationToken = default) 
        where T : class
    {
        if (_channel == null || _connection == null || !_connection.IsOpen)
        {
            _logger.LogWarning("RabbitMQ connection not available, skipping event publish");
            return;
        }

        try
        {
            var messageBody = JsonSerializer.Serialize(@event, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            var body = Encoding.UTF8.GetBytes(messageBody);
            var properties = _channel.CreateBasicProperties();
            properties.Persistent = true;
            properties.MessageId = Guid.NewGuid().ToString();
            properties.Type = typeof(T).Name;

            await _channel.BasicPublishAsync(
                exchange: _options.ExchangeName,
                routingKey: routingKey ?? "",
                basicProperties: properties,
                body: body);

            _logger.LogInformation("Published event {EventType} with ID {MessageId} to exchange {Exchange}",
                typeof(T).Name, properties.MessageId, _options.ExchangeName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish event {EventType}", typeof(T).Name);
            throw;
        }
    }
}
```

## 📥 **Consumer Implementation**

### **Background Service Consumer Pattern**

```csharp
public class FileUploadedEventConsumer : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            // Connection setup with RabbitMQOptions
            var factory = new ConnectionFactory
            {
                HostName = _options.HostName,
                Port = _options.Port,
                UserName = _options.UserName,
                Password = _options.Password,
                VirtualHost = _options.VirtualHost,
                AutomaticRecoveryEnabled = true,
                NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
            };

            _connection = await factory.CreateConnectionAsync();
            _channel = await _connection.CreateChannelAsync();

            // Declare exchange and queue
            await _channel.ExchangeDeclareAsync(_options.ExchangeName, ExchangeType.Fanout, durable: true);
            await _channel.QueueDeclareAsync(_options.QueueName, durable: true, exclusive: false, autoDelete: false);
            await _channel.QueueBindAsync(_options.QueueName, _options.ExchangeName, routingKey: "");

            // Consumer setup
            var consumer = new AsyncEventingBasicConsumer(_channel);
            consumer.ReceivedAsync += async (model, ea) =>
            {
                try
                {
                    var body = ea.Body.ToArray();
                    var message = Encoding.UTF8.GetString(body);
                    
                    var integrationEvent = JsonSerializer.Deserialize<FileUploadedIntegrationEvent>(message, new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                        PropertyNameCaseInsensitive = true
                    });

                    // Business logic filtering using constants
                    if (FileConstants.ServiceBoundaries.ShouldProcessInUserService(integrationEvent.EntityType, integrationEvent.Purpose))
                    {
                        using var scope = _serviceProvider.CreateScope();
                        var handler = scope.ServiceProvider.GetRequiredService<FileUploadedIntegrationEventHandler>();
                        await handler.HandleAsync(integrationEvent);
                    }

                    await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing event");
                    await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
                }
            };

            await _channel.BasicConsumeAsync(_options.QueueName, autoAck: false, consumer: consumer);
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in event consumer");
            throw;
        }
    }
}
```

## 🎯 **Event Processing Patterns**

### **Service Boundary Filtering**

```csharp
// Each service only processes events within its business boundary
private static bool IsUserRelatedFile(FileUploadedIntegrationEvent @event)
{
    return FileConstants.ServiceBoundaries.ShouldProcessInUserService(@event.EntityType, @event.Purpose) &&
           @event.UserId != Guid.Empty;
}

// Using constants for maintainable filtering
public static bool ShouldProcessInUserService(string? entityType, string? purpose)
{
    return !string.IsNullOrEmpty(entityType) && 
           !string.IsNullOrEmpty(purpose) &&
           string.Equals(entityType, FileConstants.EntityTypes.User, StringComparison.OrdinalIgnoreCase) &&
           FileConstants.UserFilePurposes.AllUserPurposes.Contains(purpose);
}
```

### **Idempotent Event Handling**

```csharp
public class FileUploadedIntegrationEventHandler
{
    public async Task HandleAsync(FileUploadedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        // Idempotent check - safe to replay events
        var user = await _userRepository.GetUserByIdAsync(@event.UserId);
        if (user?.Profile?.AvatarFileId == @event.FileId)
        {
            _logger.LogDebug("File {FileId} already processed for user {UserId}", @event.FileId, @event.UserId);
            return; // Already processed
        }

        // Business logic execution
        if (user?.Profile != null)
        {
            user.Profile.ConfirmAvatarUpload(@event.FileId, @event.ObjectKey);
            await _userRepository.UpdateAsync(user);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
```

## 📊 **Event Catalog**

### **File Storage Events**

| Event | Producer | Consumers | Purpose |
|-------|----------|-----------|---------|
| `FileUploadedEvent` | FileStorageService | UserService, LeadService | File upload completion |
| `FileDeletedEvent` | FileStorageService | All services | File cleanup coordination |
| `FileExpiredEvent` | FileStorageService | All services | Temporary file expiration |

### **User Management Events**

| Event | Producer | Consumers | Purpose |
|-------|----------|-----------|---------|
| `UserCreatedEvent` | UserService | All services | New user registration |
| `UserAvatarUpdatedEvent` | UserService | FileStorageService | Avatar change coordination |
| `UserDeactivatedEvent` | UserService | All services | Account deactivation |

### **Business Process Events**

| Event | Producer | Consumers | Purpose |
|-------|----------|-----------|---------|
| `OrderCreatedEvent` | OrderService | PaymentService, UserService | Order processing start |
| `PaymentCompletedEvent` | PaymentService | OrderService, FileStorageService | Payment successful |
| `LeadsheetPurchasedEvent` | OrderService | LeadService, FileStorageService | Delivery file creation |

## 🔧 **Dependency Injection Pattern**

### **Messaging Services Registration**

```csharp
public static IServiceCollection AddMessagingServices(this IServiceCollection services, IConfiguration configuration)
{
    // Configure RabbitMQ options with double-indirection
    services.Configure<RabbitMQOptions>(options =>
    {
        var hostKey = configuration["RabbitMQ:Host"];
        var portKey = configuration["RabbitMQ:Port"];
        
        options.HostName = GetConfigValue(configuration, hostKey, "localhost");
        options.Port = int.TryParse(GetConfigValue(configuration, portKey, "5672"), out var port) ? port : 5672;
        options.ExchangeName = "filestorage.events";
        options.QueueName = "userservice.file.uploaded";
    });

    // Register message publisher and consumers
    services.AddSingleton<IEventPublisher, RabbitMQEventPublisher>();
    services.AddScoped<FileUploadedIntegrationEventHandler>();
    services.AddHostedService<FileUploadedEventConsumer>();

    return services;
}
```

## 🚨 **Error Handling and Resilience**

### **Connection Resilience**

```csharp
// Automatic recovery configuration
var factory = new ConnectionFactory
{
    HostName = _options.HostName,
    Port = _options.Port,
    UserName = _options.UserName,
    Password = _options.Password,
    VirtualHost = _options.VirtualHost,
    AutomaticRecoveryEnabled = true,
    NetworkRecoveryInterval = TimeSpan.FromSeconds(10),
    RequestedHeartbeat = TimeSpan.FromSeconds(60)
};
```

### **Message Processing Errors**

```csharp
consumer.ReceivedAsync += async (model, ea) =>
{
    try
    {
        // Event processing logic
        await ProcessEvent(ea);
        await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
    }
    catch (BusinessLogicException ex)
    {
        // Business logic errors - don't requeue
        _logger.LogWarning(ex, "Business logic error processing event");
        await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
    }
    catch (Exception ex)
    {
        // Infrastructure errors - requeue for retry
        _logger.LogError(ex, "Infrastructure error processing event");
        await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
    }
};
```

## 🧪 **Testing Patterns**

### **Integration Testing**

```csharp
[Fact]
public async Task FileUploadEvent_ShouldUpdateUserProfile()
{
    // Arrange
    var testEvent = new FileUploadedIntegrationEvent
    {
        FileId = Guid.NewGuid(),
        EntityType = FileConstants.EntityTypes.User,
        Purpose = FileConstants.UserFilePurposes.Avatar,
        UserId = _testUser.Id,
        ObjectKey = "users/test-user/avatar/test-file.png"
    };

    // Act
    await _eventPublisher.PublishAsync(testEvent);
    await WaitForEventProcessing();

    // Assert
    var updatedUser = await _userRepository.GetByIdAsync(_testUser.Id);
    updatedUser.Profile.AvatarUrl.Should().Contain(testEvent.ObjectKey);
}
```

## 🔗 **Related Documentation**

- [FileStorageService Integration](../services/FileStorageService/Integration-Guide.md) - File event patterns
- [Constants and Configuration](../reference/Constants-and-Configuration.md) - Event constants
- [Cross-Service Communication](Cross-Service-Communication.md) - HTTP communication patterns
