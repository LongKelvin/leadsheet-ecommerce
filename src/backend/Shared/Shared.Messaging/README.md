# Shared.Messaging

This project contains all **message contracts** (Events and Commands) used for inter-service communication via MassTransit.

## Design Rules

### Events
- Use **Publish** (fanout to multiple consumers)
- Past tense naming (e.g., `OrderPaidEvent`, `FileUploadedEvent`)
- Represent facts that already happened
- Multiple services can subscribe

### Commands
- Use **Send** (point-to-point)
- Imperative naming (e.g., `ProcessPaymentCommand`, `PrepareFileDeliveryCommand`)
- Directed to a single service
- Exactly one consumer

## Usage

Publishers:
```csharp
await _publishEndpoint.Publish(new OrderPaidEvent { ... });
```

Consumers:
```csharp
public class OrderPaidConsumer : IConsumer<OrderPaidEvent>
{
    public async Task Consume(ConsumeContext<OrderPaidEvent> context)
    {
        var evt = context.Message;
        // orchestration logic
    }
}
```

## Transport Configuration

Transport is configured per service via `appsettings.json`:

```json
{
  "MessageBus": {
    "Provider": "RabbitMQ"  // or "AzureServiceBus"
  }
}
```

No code changes required to switch transports.
