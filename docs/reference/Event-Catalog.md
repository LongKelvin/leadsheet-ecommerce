# Event Catalog

Comprehensive catalog of all domain and integration events in the LeadSheet E-commerce platform.

## 📋 **Overview**

This catalog documents all events published and consumed across the microservices platform. Events are categorized by **Domain Events** (within service boundaries) and **Integration Events** (cross-service communication).

## 🏗️ **Event Naming Conventions**

### **Event Name Structure**
```
{Entity}{Action}Event
{Entity}{Action}IntegrationEvent
```

**Examples**:
- `UserRegisteredEvent` (Domain)
- `FileUploadedIntegrationEvent` (Integration)
- `OrderCompletedEvent` (Domain)
- `PaymentProcessedIntegrationEvent` (Integration)

### **Event Properties**
```csharp
public abstract record BaseEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
    public string EventType { get; init; }
    public Guid? UserId { get; init; }
    public string? CorrelationId { get; init; }
}

public abstract record BaseDomainEvent : BaseEvent;
public abstract record BaseIntegrationEvent : BaseEvent;
```

## 👤 **UserService Events**

### **Domain Events**

#### **UserRegisteredEvent**
```csharp
public record UserRegisteredEvent : BaseDomainEvent
{
    public Guid UserId { get; init; }
    public string Email { get; init; }
    public string FirstName { get; init; }
    public string LastName { get; init; }
    public DateTime RegistrationDate { get; init; }
    public string RegistrationSource { get; init; } // "web", "api", "social"
}
```
**Triggered**: When a new user completes registration
**Handlers**: WelcomeEmailHandler, UserAnalyticsHandler

#### **UserProfileUpdatedEvent**
```csharp
public record UserProfileUpdatedEvent : BaseDomainEvent
{
    public Guid UserId { get; init; }
    public string Email { get; init; }
    public string FirstName { get; init; }
    public string LastName { get; init; }
    public string? Bio { get; init; }
    public string? Website { get; init; }
    public Dictionary<string, object> ChangedFields { get; init; }
}
```
**Triggered**: When user updates their profile information
**Handlers**: ProfileCacheInvalidationHandler, UserSearchIndexHandler

#### **UserAvatarUpdatedEvent**
```csharp
public record UserAvatarUpdatedEvent : BaseDomainEvent
{
    public Guid UserId { get; init; }
    public string Email { get; init; }
    public Guid? NewAvatarFileId { get; init; }
    public string? NewAvatarUrl { get; init; }
    public Guid? PreviousAvatarFileId { get; init; }
    public bool HasAvatar { get; init; }
}
```
**Triggered**: When user updates or removes their avatar
**Handlers**: FileCleanupHandler, AvatarCacheHandler

#### **UserPasswordChangedEvent**
```csharp
public record UserPasswordChangedEvent : BaseDomainEvent
{
    public Guid UserId { get; init; }
    public string Email { get; init; }
    public DateTime ChangedAt { get; init; }
    public string? ChangeReason { get; init; } // "user_request", "admin_reset", "security_requirement"
}
```
**Triggered**: When user changes their password
**Handlers**: SecurityNotificationHandler, SessionInvalidationHandler

#### **UserDeactivatedEvent**
```csharp
public record UserDeactivatedEvent : BaseDomainEvent
{
    public Guid UserId { get; init; }
    public string Email { get; init; }
    public string DeactivationReason { get; init; }
    public Guid? DeactivatedBy { get; init; } // Admin user ID if applicable
    public DateTime DeactivatedAt { get; init; }
}
```
**Triggered**: When user account is deactivated
**Handlers**: DataAnonymizationHandler, OrderHistoryHandler

### **Integration Events**

#### **UserCreatedIntegrationEvent**
```csharp
public record UserCreatedIntegrationEvent : BaseIntegrationEvent
{
    public Guid UserId { get; init; }
    public string Email { get; init; }
    public string FirstName { get; init; }
    public string LastName { get; init; }
    public DateTime CreatedAt { get; init; }
    public UserRole Role { get; init; }
}
```
**Published to**: All services
**Subscribers**: OrderService, PaymentService, LeadService, FileStorageService

#### **UserProfileUpdatedIntegrationEvent**
```csharp
public record UserProfileUpdatedIntegrationEvent : BaseIntegrationEvent
{
    public Guid UserId { get; init; }
    public string Email { get; init; }
    public string FirstName { get; init; }
    public string LastName { get; init; }
    public string? AvatarUrl { get; init; }
    public Dictionary<string, object> UpdatedFields { get; init; }
}
```
**Published to**: Services that cache user data
**Subscribers**: OrderService, PaymentService, LeadService

## 📁 **FileStorageService Events**

### **Domain Events**

#### **FileUploadStartedEvent**
```csharp
public record FileUploadStartedEvent : BaseDomainEvent
{
    public Guid FileId { get; init; }
    public string FileName { get; init; }
    public string ContentType { get; init; }
    public long Size { get; init; }
    public Guid UploadedBy { get; init; }
    public string Purpose { get; init; }
    public EntityReference EntityRef { get; init; }
}
```
**Triggered**: When file upload begins
**Handlers**: UploadProgressTracker, SecurityScanHandler

#### **FileUploadCompletedEvent**
```csharp
public record FileUploadCompletedEvent : BaseDomainEvent
{
    public Guid FileId { get; init; }
    public string ObjectKey { get; init; }
    public string FileName { get; init; }
    public string ContentType { get; init; }
    public long Size { get; init; }
    public Guid UploadedBy { get; init; }
    public string Purpose { get; init; }
    public EntityReference EntityRef { get; init; }
    public TimeSpan UploadDuration { get; init; }
    public string? ThumbnailUrl { get; init; }
}
```
**Triggered**: When file upload completes successfully
**Handlers**: ThumbnailGeneratorHandler, FileIndexingHandler, VirusScanHandler

#### **FileDeletedEvent**
```csharp
public record FileDeletedEvent : BaseDomainEvent
{
    public Guid FileId { get; init; }
    public string ObjectKey { get; init; }
    public string FileName { get; init; }
    public Guid DeletedBy { get; init; }
    public string DeletionReason { get; init; }
    public EntityReference EntityRef { get; init; }
    public DateTime DeletedAt { get; init; }
}
```
**Triggered**: When file is deleted
**Handlers**: StorageCleanupHandler, AuditLogHandler

#### **FileExpiredEvent**
```csharp
public record FileExpiredEvent : BaseDomainEvent
{
    public Guid FileId { get; init; }
    public string ObjectKey { get; init; }
    public DateTime ExpiredAt { get; init; }
    public string Purpose { get; init; }
    public EntityReference EntityRef { get; init; }
    public bool AutoDeleted { get; init; }
}
```
**Triggered**: When temporary file expires
**Handlers**: FileCleanupHandler, NotificationHandler

### **Integration Events**

#### **FileUploadedIntegrationEvent**
```csharp
public record FileUploadedIntegrationEvent : BaseIntegrationEvent
{
    public Guid FileId { get; init; }
    public string ObjectKey { get; init; }
    public string FileName { get; init; }
    public string ContentType { get; init; }
    public long Size { get; init; }
    public Guid UploadedBy { get; init; }
    public string Purpose { get; init; }
    public string EntityType { get; init; }
    public Guid EntityId { get; init; }
    public string? DownloadUrl { get; init; }
    public string? ThumbnailUrl { get; init; }
}
```
**Published to**: Service owning the entity
**Subscribers**: UserService (avatars), LeadService (scores), OrderService (delivery files)

#### **FileProcessingCompletedIntegrationEvent**
```csharp
public record FileProcessingCompletedIntegrationEvent : BaseIntegrationEvent
{
    public Guid FileId { get; init; }
    public string ObjectKey { get; init; }
    public string ProcessingType { get; init; } // "thumbnail", "watermark", "compression"
    public bool ProcessingSuccessful { get; init; }
    public Dictionary<string, string> ProcessingResults { get; init; }
    public string? ErrorMessage { get; init; }
}
```
**Published to**: Originating service
**Subscribers**: Service that requested processing

## 🎵 **LeadService Events**

### **Domain Events**

#### **LeadSheetCreatedEvent**
```csharp
public record LeadSheetCreatedEvent : BaseDomainEvent
{
    public Guid LeadSheetId { get; init; }
    public string Title { get; init; }
    public string Composer { get; init; }
    public string Genre { get; init; }
    public string Key { get; init; }
    public int Tempo { get; init; }
    public string Difficulty { get; init; }
    public decimal Price { get; init; }
    public Guid CreatedBy { get; init; }
    public Guid? MainFileId { get; init; }
}
```
**Triggered**: When new leadsheet is created
**Handlers**: SearchIndexHandler, RecommendationHandler, NotificationHandler

#### **LeadSheetUpdatedEvent**
```csharp
public record LeadSheetUpdatedEvent : BaseDomainEvent
{
    public Guid LeadSheetId { get; init; }
    public string Title { get; init; }
    public string Composer { get; init; }
    public decimal Price { get; init; }
    public Guid UpdatedBy { get; init; }
    public Dictionary<string, object> ChangedFields { get; init; }
    public int Version { get; init; }
}
```
**Triggered**: When leadsheet is modified
**Handlers**: CacheInvalidationHandler, SearchIndexHandler, PriceChangeHandler

#### **LeadSheetPublishedEvent**
```csharp
public record LeadSheetPublishedEvent : BaseDomainEvent
{
    public Guid LeadSheetId { get; init; }
    public string Title { get; init; }
    public string Composer { get; init; }
    public string Genre { get; init; }
    public decimal Price { get; init; }
    public Guid PublishedBy { get; init; }
    public DateTime PublishedAt { get; init; }
}
```
**Triggered**: When leadsheet is made available for purchase
**Handlers**: ProductCatalogHandler, RecommendationHandler, NotificationHandler

#### **LeadSheetUnpublishedEvent**
```csharp
public record LeadSheetUnpublishedEvent : BaseDomainEvent
{
    public Guid LeadSheetId { get; init; }
    public string Title { get; init; }
    public string UnpublishReason { get; init; }
    public Guid UnpublishedBy { get; init; }
    public DateTime UnpublishedAt { get; init; }
}
```
**Triggered**: When leadsheet is removed from catalog
**Handlers**: CacheInvalidationHandler, OrderValidationHandler

### **Integration Events**

#### **LeadSheetCreatedIntegrationEvent**
```csharp
public record LeadSheetCreatedIntegrationEvent : BaseIntegrationEvent
{
    public Guid LeadSheetId { get; init; }
    public string Title { get; init; }
    public string Composer { get; init; }
    public string Genre { get; init; }
    public string Key { get; init; }
    public decimal Price { get; init; }
    public Guid CreatedBy { get; init; }
    public string? PreviewUrl { get; init; }
    public string? ThumbnailUrl { get; init; }
}
```
**Published to**: PaymentService, OrderService
**Subscribers**: PaymentService (product creation), OrderService (catalog sync)

#### **LeadSheetPriceChangedIntegrationEvent**
```csharp
public record LeadSheetPriceChangedIntegrationEvent : BaseIntegrationEvent
{
    public Guid LeadSheetId { get; init; }
    public decimal OldPrice { get; init; }
    public decimal NewPrice { get; init; }
    public DateTime EffectiveDate { get; init; }
    public string? ChangeReason { get; init; }
}
```
**Published to**: PaymentService, OrderService
**Subscribers**: PaymentService (product updates), OrderService (price validation)

## 💳 **PaymentService Events**

### **Domain Events**

#### **PaymentIntentCreatedEvent**
```csharp
public record PaymentIntentCreatedEvent : BaseDomainEvent
{
    public string PaymentIntentId { get; init; }
    public Guid UserId { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; }
    public List<PaymentItem> Items { get; init; }
    public string Status { get; init; }
    public DateTime CreatedAt { get; init; }
}
```
**Triggered**: When payment intent is created
**Handlers**: FraudDetectionHandler, PaymentTrackingHandler

#### **PaymentCompletedEvent**
```csharp
public record PaymentCompletedEvent : BaseDomainEvent
{
    public string PaymentIntentId { get; init; }
    public Guid UserId { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; }
    public string PaymentMethodId { get; init; }
    public List<PaymentItem> Items { get; init; }
    public DateTime ProcessedAt { get; init; }
    public string TransactionId { get; init; }
}
```
**Triggered**: When payment is successfully processed
**Handlers**: ReceiptHandler, AnalyticsHandler, FulfillmentHandler

#### **PaymentFailedEvent**
```csharp
public record PaymentFailedEvent : BaseDomainEvent
{
    public string PaymentIntentId { get; init; }
    public Guid UserId { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; }
    public string FailureReason { get; init; }
    public string ErrorCode { get; init; }
    public DateTime FailedAt { get; init; }
}
```
**Triggered**: When payment processing fails
**Handlers**: RetryHandler, NotificationHandler, AnalyticsHandler

#### **RefundProcessedEvent**
```csharp
public record RefundProcessedEvent : BaseDomainEvent
{
    public string RefundId { get; init; }
    public string PaymentIntentId { get; init; }
    public Guid UserId { get; init; }
    public decimal RefundAmount { get; init; }
    public string Currency { get; init; }
    public string RefundReason { get; init; }
    public Guid ProcessedBy { get; init; }
    public DateTime ProcessedAt { get; init; }
}
```
**Triggered**: When refund is processed
**Handlers**: NotificationHandler, AnalyticsHandler, AuditHandler

### **Integration Events**

#### **PaymentProcessedIntegrationEvent**
```csharp
public record PaymentProcessedIntegrationEvent : BaseIntegrationEvent
{
    public string PaymentIntentId { get; init; }
    public Guid UserId { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; }
    public List<PaymentItem> Items { get; init; }
    public bool PaymentSuccessful { get; init; }
    public DateTime ProcessedAt { get; init; }
    public string? FailureReason { get; init; }
}
```
**Published to**: OrderService
**Subscribers**: OrderService (order creation/fulfillment)

#### **RefundCompletedIntegrationEvent**
```csharp
public record RefundCompletedIntegrationEvent : BaseIntegrationEvent
{
    public string RefundId { get; init; }
    public Guid UserId { get; init; }
    public decimal RefundAmount { get; init; }
    public List<Guid> AffectedOrders { get; init; }
    public string RefundReason { get; init; }
    public DateTime ProcessedAt { get; init; }
}
```
**Published to**: OrderService, UserService
**Subscribers**: OrderService (order status updates), UserService (account credits)

## 🛍️ **OrderService Events**

### **Domain Events**

#### **OrderCreatedEvent**
```csharp
public record OrderCreatedEvent : BaseDomainEvent
{
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; }
    public Guid UserId { get; init; }
    public decimal TotalAmount { get; init; }
    public List<OrderItem> Items { get; init; }
    public string PaymentIntentId { get; init; }
    public OrderStatus Status { get; init; }
    public DateTime CreatedAt { get; init; }
}
```
**Triggered**: When new order is created
**Handlers**: InventoryHandler, FulfillmentHandler, AnalyticsHandler

#### **OrderStatusChangedEvent**
```csharp
public record OrderStatusChangedEvent : BaseDomainEvent
{
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; }
    public Guid UserId { get; init; }
    public OrderStatus PreviousStatus { get; init; }
    public OrderStatus NewStatus { get; init; }
    public string? StatusChangeReason { get; init; }
    public Guid? ChangedBy { get; init; }
    public DateTime ChangedAt { get; init; }
}
```
**Triggered**: When order status changes
**Handlers**: NotificationHandler, DeliveryHandler, AnalyticsHandler

#### **OrderCompletedEvent**
```csharp
public record OrderCompletedEvent : BaseDomainEvent
{
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; }
    public Guid UserId { get; init; }
    public decimal TotalAmount { get; init; }
    public List<OrderItem> Items { get; init; }
    public DateTime CompletedAt { get; init; }
    public List<DeliveryFile> DeliveryFiles { get; init; }
}
```
**Triggered**: When order fulfillment is complete
**Handlers**: DeliveryEmailHandler, ReviewRequestHandler, AnalyticsHandler

#### **OrderDeliveryFilesCreatedEvent**
```csharp
public record OrderDeliveryFilesCreatedEvent : BaseDomainEvent
{
    public Guid OrderId { get; init; }
    public Guid UserId { get; init; }
    public List<DeliveryFile> DeliveryFiles { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? ExpiresAt { get; init; }
}
```
**Triggered**: When delivery files are created/watermarked
**Handlers**: DeliveryNotificationHandler, AccessControlHandler

### **Integration Events**

#### **OrderCreatedIntegrationEvent**
```csharp
public record OrderCreatedIntegrationEvent : BaseIntegrationEvent
{
    public Guid OrderId { get; init; }
    public string OrderNumber { get; init; }
    public Guid UserId { get; init; }
    public decimal TotalAmount { get; init; }
    public List<OrderItem> Items { get; init; }
    public string Status { get; init; }
    public DateTime CreatedAt { get; init; }
}
```
**Published to**: PaymentService, FileStorageService, UserService
**Subscribers**: PaymentService (billing), FileStorageService (file preparation), UserService (purchase history)

#### **OrderFulfilledIntegrationEvent**
```csharp
public record OrderFulfilledIntegrationEvent : BaseIntegrationEvent
{
    public Guid OrderId { get; init; }
    public Guid UserId { get; init; }
    public List<Guid> LeadSheetIds { get; init; }
    public List<DeliveryFile> DeliveryFiles { get; init; }
    public DateTime FulfilledAt { get; init; }
}
```
**Published to**: UserService, LeadService
**Subscribers**: UserService (purchase tracking), LeadService (download statistics)

## 🔧 **Event Payloads**

### **Common Value Objects**

#### **EntityReference**
```csharp
public record EntityReference(string Type, Guid Id)
{
    public static EntityReference User(Guid userId) => new("user", userId);
    public static EntityReference LeadSheet(Guid leadSheetId) => new("leadsheet", leadSheetId);
    public static EntityReference Order(Guid orderId) => new("order", orderId);
}
```

#### **PaymentItem**
```csharp
public record PaymentItem
{
    public Guid LeadSheetId { get; init; }
    public string Title { get; init; }
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal TotalPrice { get; init; }
    public string LicenseType { get; init; }
}
```

#### **OrderItem**
```csharp
public record OrderItem
{
    public Guid LeadSheetId { get; init; }
    public string Title { get; init; }
    public string Composer { get; init; }
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal TotalPrice { get; init; }
    public string LicenseType { get; init; }
    public OrderItemStatus Status { get; init; }
}
```

#### **DeliveryFile**
```csharp
public record DeliveryFile
{
    public Guid LeadSheetId { get; init; }
    public string Title { get; init; }
    public Guid FileId { get; init; }
    public string ObjectKey { get; init; }
    public string DownloadUrl { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? ExpiresAt { get; init; }
    public long FileSizeBytes { get; init; }
    public string ContentType { get; init; }
}
```

## 📡 **Event Routing**

### **Exchange and Queue Configuration**

#### **Direct Exchange (Point-to-Point)**
```csharp
// Service-specific events
public static class ExchangeNames
{
    public const string UserService = "user-service.direct";
    public const string FileStorageService = "filestorage-service.direct";
    public const string LeadService = "lead-service.direct";
    public const string PaymentService = "payment-service.direct";
    public const string OrderService = "order-service.direct";
}
```

#### **Topic Exchange (Pub/Sub)**
```csharp
// Cross-service integration events
public static class IntegrationExchangeNames
{
    public const string UserEvents = "integration.user-events";
    public const string FileEvents = "integration.file-events";
    public const string LeadSheetEvents = "integration.leadsheet-events";
    public const string PaymentEvents = "integration.payment-events";
    public const string OrderEvents = "integration.order-events";
}
```

### **Routing Keys**

#### **User Events**
- `user.created` → UserCreatedIntegrationEvent
- `user.updated` → UserProfileUpdatedIntegrationEvent
- `user.avatar.updated` → UserAvatarUpdatedIntegrationEvent
- `user.deactivated` → UserDeactivatedIntegrationEvent

#### **File Events**
- `file.uploaded` → FileUploadedIntegrationEvent
- `file.processed` → FileProcessingCompletedIntegrationEvent
- `file.deleted` → FileDeletedIntegrationEvent

#### **LeadSheet Events**
- `leadsheet.created` → LeadSheetCreatedIntegrationEvent
- `leadsheet.updated` → LeadSheetUpdatedIntegrationEvent
- `leadsheet.price.changed` → LeadSheetPriceChangedIntegrationEvent

#### **Payment Events**
- `payment.processed` → PaymentProcessedIntegrationEvent
- `payment.failed` → PaymentFailedIntegrationEvent
- `refund.completed` → RefundCompletedIntegrationEvent

#### **Order Events**
- `order.created` → OrderCreatedIntegrationEvent
- `order.fulfilled` → OrderFulfilledIntegrationEvent
- `order.cancelled` → OrderCancelledIntegrationEvent

## 🔄 **Event Versioning**

### **Version Strategy**
Events use semantic versioning for breaking changes:

```csharp
public record UserCreatedIntegrationEvent_V2 : BaseIntegrationEvent
{
    public string SchemaVersion => "2.0.0";
    // New fields added
    public UserPreferences Preferences { get; init; }
    public string RegistrationSource { get; init; }
    
    // Backward compatibility mapping
    public UserCreatedIntegrationEvent ToV1() => new()
    {
        UserId = UserId,
        Email = Email,
        FirstName = FirstName,
        LastName = LastName
    };
}
```

### **Event Migration Handler**
```csharp
public class EventVersionHandler
{
    public T HandleEventVersion<T>(string eventJson, string eventType) where T : BaseIntegrationEvent
    {
        var eventData = JsonSerializer.Deserialize<JsonElement>(eventJson);
        
        return eventType switch
        {
            "UserCreatedIntegrationEvent" when eventData.TryGetProperty("SchemaVersion", out var version) =>
                version.GetString() switch
                {
                    "1.0.0" => JsonSerializer.Deserialize<UserCreatedIntegrationEvent>(eventJson),
                    "2.0.0" => JsonSerializer.Deserialize<UserCreatedIntegrationEvent_V2>(eventJson).ToV1(),
                    _ => throw new UnsupportedEventVersionException(eventType, version.GetString())
                },
            _ => JsonSerializer.Deserialize<T>(eventJson)
        };
    }
}
```

## 📊 **Event Monitoring**

### **Event Metrics**
- **Event publish rate** per service
- **Event processing latency** per consumer
- **Dead letter queue** size
- **Event failure rate** by event type
- **Consumer lag** per queue

### **Event Tracing**
```csharp
public class EventTracingHandler
{
    public async Task PublishWithTracing<T>(T @event) where T : BaseIntegrationEvent
    {
        using var activity = ActivitySource.StartActivity($"Event.Publish.{typeof(T).Name}");
        activity?.SetTag("event.type", typeof(T).Name);
        activity?.SetTag("event.id", @event.EventId.ToString());
        activity?.SetTag("correlation.id", @event.CorrelationId);
        
        await _eventPublisher.PublishAsync(@event);
    }
}
```

## 🧪 **Testing Events**

### **Event Testing Utilities**
```csharp
public class EventTestHelper
{
    public static async Task<T> WaitForEvent<T>(TimeSpan timeout = default) where T : BaseIntegrationEvent
    {
        timeout = timeout == default ? TimeSpan.FromSeconds(30) : timeout;
        var eventReceived = new TaskCompletionSource<T>();
        
        // Subscribe to test event bus
        _testEventBus.Subscribe<T>(evt => eventReceived.SetResult(evt));
        
        return await eventReceived.Task.WaitAsync(timeout);
    }
    
    public static void VerifyEventPublished<T>() where T : BaseIntegrationEvent
    {
        _publishedEvents.Should().ContainSingle(e => e is T);
    }
}
```

### **Integration Test Example**
```csharp
[Fact]
public async Task UserRegistration_ShouldPublishUserCreatedEvent()
{
    // Arrange
    var registerRequest = new RegisterUserRequest 
    { 
        Email = "test@example.com", 
        Password = "Test123!" 
    };

    // Act
    await _userController.Register(registerRequest);

    // Assert
    var userCreatedEvent = await EventTestHelper.WaitForEvent<UserCreatedIntegrationEvent>();
    userCreatedEvent.Email.Should().Be("test@example.com");
}
```

## 🔗 **Related Documentation**

- [Event-Driven Architecture](../integration/Event-Driven-Architecture.md) - Implementation patterns
- [Cross-Service Communication](../integration/Cross-Service-Communication.md) - HTTP communication
- [Constants and Configuration](Constants-and-Configuration.md) - Event configuration constants
