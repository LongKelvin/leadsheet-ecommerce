# MassTransit Quick Reference Card

## Publishing Events

```csharp
public class YourService
{
    private readonly IPublishEndpoint _publishEndpoint;

    public YourService(IPublishEndpoint publishEndpoint)
    {
        _publishEndpoint = publishEndpoint;
    }

    public async Task DoSomethingAsync()
    {
        // Your business logic
        
        // Publish event (fanout to multiple consumers)
        await _publishEndpoint.Publish(new OrderPaidEvent
        {
            OrderId = orderId,
            Amount = amount,
            PaidAt = DateTime.UtcNow
        });
    }
}
```

## Sending Commands

```csharp
public class YourService
{
    private readonly ISendEndpointProvider _sendEndpointProvider;

    public YourService(ISendEndpointProvider sendEndpointProvider)
    {
        _sendEndpointProvider = sendEndpointProvider;
    }

    public async Task RequestPaymentAsync()
    {
        var endpoint = await _sendEndpointProvider.GetSendEndpoint(
            new Uri("queue:payment-service"));
            
        await endpoint.Send(new ProcessPaymentCommand
        {
            OrderId = orderId,
            Amount = amount
        });
    }
}
```

## Consuming Messages

```csharp
public class OrderPaidConsumer : IConsumer<OrderPaidEvent>
{
    private readonly ILogger<OrderPaidConsumer> _logger;
    private readonly IYourService _service;

    public OrderPaidConsumer(
        ILogger<OrderPaidConsumer> logger,
        IYourService service)
    {
        _logger = logger;
        _service = service;
    }

    public async Task Consume(ConsumeContext<OrderPaidEvent> context)
    {
        var message = context.Message;
        
        _logger.LogInformation("Processing order {OrderId}", message.OrderId);
        
        // Orchestration logic only
        await _service.HandleOrderPaid(message.OrderId);
        
        // Throw exception to trigger retry (don't catch and swallow)
        // MassTransit handles ACK/NACK automatically
    }
}
```

## Configuration Template

### Step 1: Create MessageBusOptions.cs
```csharp
namespace YourService.Infrastructure.Configuration;

public sealed class MessageBusOptions
{
    public const string SectionName = "MessageBus";
    public string Provider { get; set; } = "RabbitMQ";
    public RabbitMQConfig RabbitMQ { get; set; } = new();
    public AzureServiceBusConfig AzureServiceBus { get; set; } = new();
}

public sealed class RabbitMQConfig
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string Username { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string VirtualHost { get; set; } = "/";
}

public sealed class AzureServiceBusConfig
{
    public string ConnectionString { get; set; } = string.Empty;
}
```

### Step 2: Create MassTransitExtensions.cs
```csharp
namespace YourService.Infrastructure.Extensions;

public static class MassTransitExtensions
{
    public static IServiceCollection AddMassTransitMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<MessageBusOptions>()
            .Bind(configuration.GetSection(MessageBusOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddMassTransit(x =>
        {
            // Register all consumers in this assembly
            x.AddConsumersFromNamespaceContaining<YourConsumer>();
            
            // Or register individually
            x.AddConsumer<OrderPaidConsumer>();
            x.AddConsumer<PaymentFailedConsumer>();

            var provider = configuration["MessageBus:Provider"];

            if (provider == "RabbitMQ")
            {
                x.UsingRabbitMq((context, cfg) =>
                {
                    var options = context.GetRequiredService<IOptions<MessageBusOptions>>().Value;
                    
                    cfg.Host(options.RabbitMQ.Host, options.RabbitMQ.VirtualHost, h =>
                    {
                        h.Username(options.RabbitMQ.Username);
                        h.Password(options.RabbitMQ.Password);
                    });

                    cfg.UseMessageRetry(r =>
                    {
                        r.Exponential(
                            retryLimit: 5,
                            minInterval: TimeSpan.FromSeconds(1),
                            maxInterval: TimeSpan.FromSeconds(30),
                            intervalDelta: TimeSpan.FromSeconds(5));
                    });

                    cfg.UseInMemoryOutbox(context);
                    cfg.ConfigureEndpoints(context);
                });
            }
            else if (provider == "AzureServiceBus")
            {
                x.UsingAzureServiceBus((context, cfg) =>
                {
                    var options = context.GetRequiredService<IOptions<MessageBusOptions>>().Value;
                    cfg.Host(options.AzureServiceBus.ConnectionString);

                    cfg.UseMessageRetry(r =>
                    {
                        r.Exponential(
                            retryLimit: 5,
                            minInterval: TimeSpan.FromSeconds(1),
                            maxInterval: TimeSpan.FromSeconds(30),
                            intervalDelta: TimeSpan.FromSeconds(5));
                    });

                    cfg.UseInMemoryOutbox(context);
                    cfg.ConfigureEndpoints(context);
                });
            }
        });

        return services;
    }
}
```

### Step 3: Update DependencyInjection.cs
```csharp
public static IServiceCollection AddInfrastructure(
    this IServiceCollection services,
    IConfiguration configuration)
{
    // ... other registrations
    
    services.AddMassTransitMessaging(configuration);
    
    return services;
}
```

### Step 4: Update csproj
```xml
<ItemGroup>
  <PackageReference Include="MassTransit" Version="8.3.4" />
  <PackageReference Include="MassTransit.RabbitMQ" Version="8.3.4" />
  <PackageReference Include="MassTransit.Azure.ServiceBus.Core" Version="8.3.4" />
</ItemGroup>

<ItemGroup>
  <ProjectReference Include="..\..\Shared\Shared.Messaging\Shared.Messaging.csproj" />
</ItemGroup>
```

### Step 5: Update appsettings.json
```json
{
  "MessageBus": {
    "Provider": "MESSAGEBUS_PROVIDER",
    "RabbitMQ": {
      "Host": "RABBITMQ_HOST",
      "Port": 5672,
      "Username": "RABBITMQ_USERNAME",
      "Password": "RABBITMQ_PASSWORD",
      "VirtualHost": "/"
    },
    "AzureServiceBus": {
      "ConnectionString": "AZURE_SERVICEBUS_CONNECTION_STRING"
    }
  }
}
```

### Step 6: Update appsettings.Development.json
```json
{
  "MessageBus": {
    "Provider": "RabbitMQ"
  },
  "Logging": {
    "LogLevel": {
      "MassTransit": "Debug"
    }
  }
}
```

### Step 7: Create appsettings.Production.json
```json
{
  "MessageBus": {
    "Provider": "AzureServiceBus"
  }
}
```

## Message Contract Template

### Event (Past Tense)
```csharp
namespace Shared.Messaging.Events;

/// <summary>
/// Published when an order has been paid successfully.
/// Published by: OrderService
/// Consumed by: FileDeliveryService, NotificationService
/// </summary>
public record OrderPaidEvent
{
    public Guid OrderId { get; init; }
    public Guid UserId { get; init; }
    public decimal Amount { get; init; }
    public DateTime PaidAt { get; init; }
}
```

### Command (Imperative)
```csharp
namespace Shared.Messaging.Commands;

/// <summary>
/// Directs PaymentService to process payment for an order.
/// Sent by: OrderService
/// Consumed by: PaymentService
/// </summary>
public record ProcessPaymentCommand
{
    public Guid OrderId { get; init; }
    public decimal Amount { get; init; }
    public string PaymentMethodId { get; init; } = string.Empty;
}
```

## Common Patterns

### Publish-Subscribe (Events)
```csharp
// Publisher
await _publishEndpoint.Publish(new OrderPaidEvent { ... });

// Multiple Consumers (different services)
public class FileDeliveryConsumer : IConsumer<OrderPaidEvent> { }
public class NotificationConsumer : IConsumer<OrderPaidEvent> { }
public class AnalyticsConsumer : IConsumer<OrderPaidEvent> { }
```

### Request-Response Pattern
```csharp
// Requester
var client = _bus.CreateRequestClient<GetOrderQuery>();
var response = await client.GetResponse<OrderResponse>(new GetOrderQuery { OrderId = id });
return response.Message;

// Responder
public class GetOrderQueryConsumer : IConsumer<GetOrderQuery>
{
    public async Task Consume(ConsumeContext<GetOrderQuery> context)
    {
        var order = await _repository.GetAsync(context.Message.OrderId);
        await context.RespondAsync(new OrderResponse { ... });
    }
}
```

### Saga Pattern (State Machine)
```csharp
public class OrderStateMachine : MassTransitStateMachine<OrderState>
{
    public OrderStateMachine()
    {
        Event(() => OrderCreated);
        Event(() => PaymentReceived);
        
        Initially(
            When(OrderCreated)
                .Then(context => context.Saga.OrderId = context.Message.OrderId)
                .TransitionTo(AwaitingPayment));
                
        During(AwaitingPayment,
            When(PaymentReceived)
                .TransitionTo(Completed));
    }
}
```

## Environment Variables

### .env (Development)
```bash
MESSAGEBUS_PROVIDER=RabbitMQ
RABBITMQ_HOST=localhost
RABBITMQ_PORT=5672
RABBITMQ_USERNAME=guest
RABBITMQ_PASSWORD=guest
```

### Azure Key Vault (Production)
```bash
MESSAGEBUS_PROVIDER=AzureServiceBus
AZURE_SERVICEBUS_CONNECTION_STRING=Endpoint=sb://...
```

## Troubleshooting

### Messages not being consumed
- Check queue naming conventions (MassTransit uses kebab-case by default)
- Verify consumer is registered: `x.AddConsumer<YourConsumer>()`
- Check logs for connection errors

### Retry not working
- Ensure `UseMessageRetry` is configured
- Throw exceptions (don't catch and suppress them)
- Check dead-letter queue for permanently failed messages

### Slow message processing
- Check for blocking operations in consumers
- Consider using `IJobConsumer<T>` for long-running operations
- Increase concurrent message limit: `cfg.ConcurrentMessageLimit = 10`

## Testing

### Unit Tests
```csharp
[Fact]
public async Task Consumer_Should_Process_Message()
{
    var harness = new InMemoryTestHarness();
    var consumer = harness.Consumer<OrderPaidConsumer>();

    await harness.Start();
    
    await harness.InputQueueSendEndpoint.Send(new OrderPaidEvent { ... });
    
    Assert.True(await harness.Consumed.Any<OrderPaidEvent>());
    Assert.True(await consumer.Consumed.Any<OrderPaidEvent>());
    
    await harness.Stop();
}
```

## Best Practices

✅ **DO**:
- Use `record` types for messages
- Keep messages immutable
- Use past tense for events
- Use imperative for commands
- Throw exceptions to trigger retry
- Log at consumer entry/exit
- Use correlation IDs

❌ **DON'T**:
- Include behavior in message classes
- Catch and suppress exceptions in consumers
- Do heavy processing in consumers (delegate to handlers)
- Use primitive types when value objects are better
- Hardcode queue/exchange names
- Put infrastructure details in message contracts

## See Also
- `MASSTRANSIT_MIGRATION_GUIDE.md` - Full migration guide
- `MIGRATION_COMPLETE_NOTIFICATION_SERVICE.md` - Example migration
- MassTransit Documentation: https://masstransit.io/
