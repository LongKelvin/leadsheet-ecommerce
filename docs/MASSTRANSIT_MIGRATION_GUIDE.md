# MassTransit Migration Guide

## Overview
This document tracks the migration from **raw RabbitMQ Client** to **MassTransit** across all backend microservices.

**Goal**: Use RabbitMQ for local development, Azure Service Bus for production, with configuration-only transport switching.

**Status**: ✅ NotificationService MIGRATED | 🔄 In Progress

---

## Migration Status

| Service | Status | Date Completed | Notes |
|---------|--------|---------------|-------|
| **NotificationService** | ✅ **COMPLETE** | 2026-01-05 | Consumer only (FileDeliveryPreparedEvent) |
| PaymentService | 🔄 TODO | - | Publishers + consumers |
| OrderService | 🔄 TODO | - | Publishers + consumers |
| FileStorageService | 🔄 TODO | - | Publishers only |
| FileDeliveryService | 🔄 TODO | - | Publisher (FileDeliveryPreparedEvent) |
| UserService | 🔄 TODO | - | Consumers only |
| LeadService | 🔄 TODO | - | Consumers + publishers |
| SheetImageProcessingService | 🔄 TODO | - | Consumers + publishers |

---

## ✅ NotificationService Migration (COMPLETED)

### What Was Done

#### 1. Package References Updated
**File**: `NotificationService.Infrastructure.csproj`

**Removed**:
```xml
<PackageReference Include="RabbitMQ.Client" Version="7.1.2" />
```

**Added**:
```xml
<PackageReference Include="MassTransit" Version="8.3.4" />
<PackageReference Include="MassTransit.RabbitMQ" Version="8.3.4" />
<PackageReference Include="MassTransit.Azure.ServiceBus.Core" Version="8.3.4" />
<ProjectReference Include="..\..\Shared\Shared.Messaging\Shared.Messaging.csproj" />
```

#### 2. Created Message Contract
**File**: `Shared.Messaging/Events/FileDeliveryPreparedEvent.cs`

```csharp
public record FileDeliveryPreparedEvent
{
    public Guid EventId { get; init; }
    public DateTime OccurredAt { get; init; }
    public Guid OrderId { get; init; }
    public string BuyerEmail { get; init; } = string.Empty;
    public string? BuyerName { get; init; }
    public List<DeliveryItem> DeliveryItems { get; init; } = new();
}
```

#### 3. Created MassTransit Consumer
**File**: `NotificationService.Infrastructure/Messaging/FileDeliveryPreparedConsumer.cs`

```csharp
public sealed class FileDeliveryPreparedConsumer : IConsumer<FileDeliveryPreparedEvent>
{
    public async Task Consume(ConsumeContext<FileDeliveryPreparedEvent> context)
    {
        var message = context.Message;
        // Map to application event and handle
        await _handler.HandleAsync(integrationEvent, context.CancellationToken);
    }
}
```

**Key Points**:
- No manual ACK/NACK
- No serialization logic
- Throw exception to trigger retry
- Orchestration only

#### 4. Created MassTransit Configuration
**File**: `NotificationService.Infrastructure/Extensions/MassTransitExtensions.cs`

```csharp
public static IServiceCollection AddMassTransitMessaging(
    this IServiceCollection services,
    IConfiguration configuration)
{
    services.AddMassTransit(x =>
    {
        x.AddConsumer<FileDeliveryPreparedConsumer>();

        var provider = configuration["MessageBus:Provider"];

        if (provider == "RabbitMQ")
        {
            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(...);
                cfg.UseMessageRetry(r => r.Exponential(...));
                cfg.UseInMemoryOutbox(context);
                cfg.ConfigureEndpoints(context);
            });
        }
        else if (provider == "AzureServiceBus")
        {
            x.UsingAzureServiceBus((context, cfg) =>
            {
                cfg.Host(connectionString);
                cfg.UseMessageRetry(r => r.Exponential(...));
                cfg.UseInMemoryOutbox(context);
                cfg.ConfigureEndpoints(context);
            });
        }
    });
}
```

#### 5. Created MessageBusOptions
**File**: `NotificationService.Infrastructure/Configuration/MessageBusOptions.cs`

```csharp
public sealed class MessageBusOptions
{
    public string Provider { get; set; } = "RabbitMQ";
    public RabbitMQConfig RabbitMQ { get; set; } = new();
    public AzureServiceBusConfig AzureServiceBus { get; set; } = new();
}
```

#### 6. Updated Configuration Files

**appsettings.json** (double-indirection):
```json
{
  "MessageBus": {
    "Provider": "MESSAGEBUS_PROVIDER",
    "RabbitMQ": {
      "Host": "RABBITMQ_HOST",
      "Port": 5672,
      "Username": "RABBITMQ_USERNAME",
      "Password": "RABBITMQ_PASSWORD"
    },
    "AzureServiceBus": {
      "ConnectionString": "AZURE_SERVICEBUS_CONNECTION_STRING"
    }
  }
}
```

**appsettings.Development.json**:
```json
{
  "MessageBus": {
    "Provider": "RabbitMQ"
  }
}
```

**appsettings.Production.json**:
```json
{
  "MessageBus": {
    "Provider": "AzureServiceBus"
  }
}
```

#### 7. Updated Dependency Injection
**File**: `NotificationService.Infrastructure/DependencyInjection.cs`

**Removed**:
```csharp
services.AddOptions<RabbitMQOptions>()...
services.AddHostedService<FileDeliveryPreparedEventConsumer>();
```

**Added**:
```csharp
services.AddOptions<MessageBusOptions>()...
services.AddMassTransitMessaging(configuration);
```

#### 8. Removed Old Files
- ❌ `FileDeliveryPreparedEventConsumer.cs` (old RabbitMQ BackgroundService)
- ❌ `RabbitMQOptions.cs` (old configuration)

### Build Verification
```powershell
dotnet build src/backend/NotificationService/NotificationService.Api
# ✅ Build succeeded
```

---

## Shared.Messaging Project

### Purpose
Central location for **all message contracts** used across services.

### Structure
```
Shared.Messaging/
├── Events/
│   ├── FileDeliveryPreparedEvent.cs
│   ├── OrderEvents.cs (OrderCreatedEvent, OrderPaidEvent, OrderCancelledEvent)
│   ├── PaymentEvents.cs (PaymentSucceededEvent, PaymentFailedEvent)
│   └── FileStorageEvents.cs (FileUploadedEvent, FileDeletedEvent, FileReplacedEvent)
├── Commands/
│   ├── ProcessPaymentCommand.cs
│   └── PrepareFileDeliveryCommand.cs
├── Shared.Messaging.csproj
└── README.md
```

### Design Rules
- **Events**: Past tense, use `Publish`, fanout to multiple consumers
- **Commands**: Imperative, use `Send`, point-to-point to single consumer
- No infrastructure details in contracts
- Use `record` types
- No RabbitMQ or Azure-specific naming

---

## Migration Checklist (Per Service)

Use this checklist when migrating each service:

### Phase 1: Setup
- [ ] Add MassTransit packages to `*.Infrastructure.csproj`
- [ ] Add reference to `Shared.Messaging`
- [ ] Remove `RabbitMQ.Client` package
- [ ] Identify all published/consumed messages

### Phase 2: Message Contracts
- [ ] Create or verify contracts in `Shared.Messaging`
- [ ] Use `record` types
- [ ] Follow naming conventions (Events = past tense, Commands = imperative)

### Phase 3: Publishers
- [ ] Replace `channel.BasicPublish` with `IPublishEndpoint.Publish` (events)
- [ ] Replace with `ISendEndpointProvider.Send` (commands)
- [ ] Remove serialization logic
- [ ] Remove try/catch around publish

### Phase 4: Consumers
- [ ] Create `IConsumer<TMessage>` implementations
- [ ] Remove manual ACK/NACK
- [ ] Remove deserialization logic
- [ ] Throw exceptions to trigger retry (don't catch and swallow)

### Phase 5: Configuration
- [ ] Create `MassTransitExtensions.cs` in `*.Infrastructure/Extensions/`
- [ ] Create `MessageBusOptions.cs` in `*.Infrastructure/Configuration/`
- [ ] Configure retry policy (exponential backoff)
- [ ] Add `UseInMemoryOutbox`
- [ ] Call `ConfigureEndpoints`

### Phase 6: Dependency Injection
- [ ] Register consumers with `AddMassTransit`
- [ ] Remove old RabbitMQ DI registrations
- [ ] Update `DependencyInjection.cs`

### Phase 7: Configuration Files
- [ ] Update `appsettings.json` with double-indirection
- [ ] Set `Provider: "RabbitMQ"` in `appsettings.Development.json`
- [ ] Set `Provider: "AzureServiceBus"` in `appsettings.Production.json`

### Phase 8: Cleanup
- [ ] Delete old RabbitMQ consumer/publisher classes
- [ ] Delete old RabbitMQ options classes
- [ ] Remove unused usings

### Phase 9: Verification
- [ ] Build service successfully
- [ ] Run locally with RabbitMQ
- [ ] Verify message consumption/publishing
- [ ] Check logs for MassTransit activity

### Phase 10: Commit
- [ ] One service per commit
- [ ] Use conventional commit format:
  ```
  refactor(notification-service): migrate messaging to masstransit
  
  - Replace RabbitMQ.Client with MassTransit
  - Add Shared.Messaging contracts
  - Configure for RabbitMQ (dev) and Azure Service Bus (prod)
  - Remove old RabbitMQ consumer implementation
  ```

---

## Common Patterns

### Publishing Events
**❌ Old (RabbitMQ)**:
```csharp
var factory = new ConnectionFactory { ... };
var connection = await factory.CreateConnectionAsync();
var channel = await connection.CreateChannelAsync();
var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evt));
await channel.BasicPublishAsync(exchange, routingKey, body);
```

**✅ New (MassTransit)**:
```csharp
public class OrderService
{
    private readonly IPublishEndpoint _publishEndpoint;
    
    public async Task CompleteOrderAsync(Order order)
    {
        // Business logic
        
        await _publishEndpoint.Publish(new OrderPaidEvent
        {
            OrderId = order.Id,
            Amount = order.TotalAmount,
            PaidAt = DateTime.UtcNow
        });
    }
}
```

### Consuming Events
**❌ Old (RabbitMQ)**:
```csharp
public class RabbitMQConsumer : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken token)
    {
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);
            var evt = JsonSerializer.Deserialize<OrderPaidEvent>(message);
            
            try
            {
                await HandleAsync(evt);
                await channel.BasicAckAsync(ea.DeliveryTag, false);
            }
            catch
            {
                await channel.BasicNackAsync(ea.DeliveryTag, false, true);
            }
        };
    }
}
```

**✅ New (MassTransit)**:
```csharp
public class OrderPaidConsumer : IConsumer<OrderPaidEvent>
{
    public async Task Consume(ConsumeContext<OrderPaidEvent> context)
    {
        var evt = context.Message;
        
        // Orchestration logic only
        // Throw exception to trigger retry
        await _handler.HandleAsync(evt);
    }
}
```

### Retry Configuration
```csharp
cfg.UseMessageRetry(r =>
{
    r.Exponential(
        retryLimit: 5,
        minInterval: TimeSpan.FromSeconds(1),
        maxInterval: TimeSpan.FromSeconds(30),
        intervalDelta: TimeSpan.FromSeconds(5));
});
```

### Outbox Pattern
```csharp
cfg.UseInMemoryOutbox(context);
```

This ensures messages are published only after the transaction commits.

---

## Environment Variables

### Development (.env)
```bash
MESSAGEBUS_PROVIDER=RabbitMQ
RABBITMQ_HOST=localhost
RABBITMQ_PORT=5672
RABBITMQ_USERNAME=guest
RABBITMQ_PASSWORD=guest
```

### Production (Azure Key Vault)
```bash
MESSAGEBUS_PROVIDER=AzureServiceBus
AZURE_SERVICEBUS_CONNECTION_STRING=<from-key-vault>
```

---

## Testing

### Local Testing with RabbitMQ
```powershell
# Start infrastructure
docker-compose -f devops/docker-compose.infrastructure.yaml up -d

# Run service
dotnet run --project src/backend/NotificationService/NotificationService.Api
```

### Unit Tests
Use MassTransit test harness:
```csharp
services.AddMassTransitTestHarness(cfg =>
{
    cfg.AddConsumer<FileDeliveryPreparedConsumer>();
});
```

---

## Next Steps

1. ✅ NotificationService - COMPLETE
2. 🔄 PaymentService - TODO
3. 🔄 OrderService - TODO
4. 🔄 FileDeliveryService - TODO
5. 🔄 FileStorageService - TODO
6. 🔄 UserService - TODO
7. 🔄 LeadService - TODO
8. 🔄 SheetImageProcessingService - TODO

---

## Troubleshooting

### Issue: Consumer not receiving messages
**Solution**: Check queue naming. MassTransit uses convention-based naming:
- Events: `<ServiceName>-<EventName>` (e.g., `NotificationService-FileDeliveryPreparedEvent`)
- Commands: `<QueueName>` (explicit)

### Issue: Ambiguous type references
**Solution**: Use fully qualified names when mapping between Shared and local types.

### Issue: Port configuration for RabbitMQ
**Note**: MassTransit RabbitMQ doesn't expose port in fluent API. Use host string format: `host:port`

---

## Architecture Compliance

✅ **No RabbitMQ.Client references**  
✅ **No Azure.Messaging.ServiceBus direct references**  
✅ **MassTransit as single messaging abstraction**  
✅ **Message contracts in Shared project**  
✅ **Configuration-based transport switching**  
✅ **One service per commit**  
✅ **No emojis in code/logs** (only in docs)  
✅ **Double-indirection configuration**

---

## Definition of Done

A service is fully migrated when:

1. ✅ No `RabbitMQ.Client` code remains
2. ✅ All publishers use `IPublishEndpoint` / `ISendEndpointProvider`
3. ✅ All consumers implement `IConsumer<T>`
4. ✅ Configuration supports both RabbitMQ and Azure Service Bus
5. ✅ Service builds successfully
6. ✅ Service runs locally with RabbitMQ
7. ✅ No business logic changes were required
8. ✅ Old RabbitMQ files deleted
9. ✅ Committed to git with proper message

---

**Last Updated**: 2026-01-05  
**Migration Progress**: 1/8 services (12.5%)
