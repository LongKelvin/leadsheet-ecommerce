# PaymentService Documentation

## ServiceOverview

PaymentService handles payment processing, webhook integration, and payment status management for the LeadSheet E-commerce platform. It provides provider-agnostic payment abstraction with Stripe as the initial implementation, supporting secure payment intent creation and webhook-driven status updates.

**Technology Stack:**
- ASP.NET Core 9.0
- Entity Framework Core 9.0
- PostgreSQL 15
- MediatR (CQRS)
- FluentValidation
- Stripe.NET SDK

**Running Environment:**
- Development HTTP: `http://localhost:5141`
- Docker: `http://paymentservice:5002`

## ResponsibilitiesAndBoundaries

### Core Responsibilities
- Payment intent creation with payment providers (Stripe)
- Secure webhook verification and processing
- Payment status transitions (Created → Processing → Succeeded/Failed)
- Idempotent webhook event handling
- Payment-to-order association tracking
- Provider-agnostic payment abstraction

### Boundary Rules
- Does NOT manage orders (delegates to OrderService)
- Does NOT handle user authentication (delegates to UserService/ApiGateway)
- Does NOT store payment method details (delegates to payment provider)
- Does NOT initiate refunds (not yet implemented)
- Owns payment lifecycle and provider integration only

## Architecture

### CQRS Pattern with MediatR

Commands and Queries organized under `Application/`:

```
Commands/
└── CreatePayment/
    ├── CreatePaymentCommand.cs
    ├── CreatePaymentCommandHandler.cs
    └── CreatePaymentCommandValidator.cs
Queries/
└── GetPayment/
    ├── GetPaymentQuery.cs
    ├── GetPaymentQueryHandler.cs
    ├── GetPaymentByOrderQuery.cs
    └── GetPaymentByOrderQueryHandler.cs
```

### Payment Lifecycle State Machine

```
Created → Processing → Succeeded
   ↓          ↓            
Cancelled   Failed
```

**Status Definitions:**
- **Created**: Payment intent created with provider, awaiting customer action
- **Processing**: Payment provider is processing the payment
- **Succeeded**: Payment confirmed by provider via webhook (TRUSTED SOURCE)
- **Failed**: Payment failed due to declined card, insufficient funds, or provider error
- **Cancelled**: Payment cancelled by customer or timed out

### Webhook-Driven Architecture

```
1. Client → POST /api/payments (CreatePaymentCommand)
2. PaymentService → Stripe API: Create PaymentIntent
3. Stripe returns: { paymentIntentId, clientSecret }
4. PaymentService saves Payment with Status=Created
5. Return clientSecret to client
6. Client completes payment via Stripe Elements
7. Stripe → POST /api/payments/webhooks/stripe (webhook)
8. PaymentService verifies webhook signature
9. PaymentService updates Payment.Status = Succeeded
10. Domain event published: PaymentSucceededEvent
```

### Provider Abstraction Layer

All provider-specific logic is isolated behind `IPaymentProvider` interface:

```csharp
public interface IPaymentProvider
{
    PaymentProvider ProviderType { get; }
    
    Task<PaymentProviderResult> CreatePaymentAsync(...);
    Task<PaymentWebhookEvent?> VerifyAndParseWebhookAsync(...);
}
```

**Implementations:**
- `StripePaymentProvider`: Stripe SDK wrapper

**Factory:** `PaymentProviderFactory` resolves provider by enum or string name

## ApiEndpoints

### Payment Operations

| Method | Path | Auth Required | Description |
|--------|------|---------------|-------------|
| POST | `/api/payments` | Yes | Create payment intent for order |
| GET | `/api/payments/{id}` | Yes | Get payment by ID |
| GET | `/api/payments/order/{orderId}` | Yes | Get payment by order ID |
| GET | `/health` | No | Service health status |

### Webhook Operations

| Method | Path | Auth Required | Description |
|--------|------|---------------|-------------|
| POST | `/api/payments/webhooks/{provider}` | No (signature verified) | Handle provider webhook events |
| GET | `/api/payments/webhooks/health` | No | Webhook endpoint health check |

## CommandsAndQueries

### Payment Commands

#### CreatePaymentCommand
```csharp
public sealed record CreatePaymentCommand : IRequest<CreatePaymentResponse>
{
    public required Guid OrderId { get; init; }
    public required Guid UserId { get; init; }
    public required PaymentProvider Provider { get; init; }
    public required long AmountInCents { get; init; }
    public required string Currency { get; init; }
    public Dictionary<string, string>? Metadata { get; init; }
}
```

**Validation Rules:**
- OrderId: Required, cannot be empty GUID
- UserId: Required, cannot be empty GUID
- Provider: Must be valid enum (Stripe, PayPal, etc.)
- AmountInCents: Must be > 0
- Currency: Required, must be valid ISO 4217 code (USD, EUR, GBP)

**Handler:** `CreatePaymentCommandHandler`
- Validates order doesn't already have payment (one payment per order)
- Resolves payment provider via `IPaymentProviderFactory`
- Calls provider to create payment intent (e.g., Stripe PaymentIntent)
- Creates Payment domain entity with Status=Created
- Adds provider metadata to Payment entity
- Persists to database
- Returns response with clientSecret for frontend payment completion

**Response:**
```csharp
public class CreatePaymentResponse
{
    public Guid PaymentId { get; set; }
    public Guid OrderId { get; set; }
    public string Provider { get; set; }
    public string ProviderPaymentId { get; set; }
    public string ClientSecret { get; set; }
    public string Status { get; set; }
    public long AmountInCents { get; set; }
    public string Currency { get; set; }
    public DateTime CreatedAt { get; set; }
}
```

### Payment Queries

#### GetPaymentQuery
```csharp
public sealed record GetPaymentQuery : IRequest<PaymentResponse?>
{
    public required Guid PaymentId { get; init; }
}
```

**Handler:** `GetPaymentQueryHandler`
- Queries payment by ID
- Returns null if not found
- Maps Payment entity to PaymentResponse DTO

#### GetPaymentByOrderQuery
```csharp
public sealed record GetPaymentByOrderQuery : IRequest<PaymentResponse?>
{
    public required Guid OrderId { get; init; }
}
```

**Handler:** `GetPaymentByOrderQueryHandler`
- Queries payment by OrderId
- Returns null if not found
- Maps Payment entity to PaymentResponse DTO

## Events

### PublishedEvents

#### PaymentCreatedEvent

Domain event published when payment is created (Status=Created).

**Event Structure:**
```csharp
public class PaymentCreatedEvent : IDomainEvent
{
    public Guid PaymentId { get; init; }
    public Guid OrderId { get; init; }
    public Guid UserId { get; init; }
    public PaymentProvider Provider { get; init; }
    public Money Amount { get; init; }
    public string ProviderPaymentId { get; init; }
}
```

**Consumers:** Not currently consumed by other services

#### PaymentSucceededEvent

Domain event published when payment succeeds via webhook (Status=Succeeded).

**Event Structure:**
```csharp
public class PaymentSucceededEvent : IDomainEvent
{
    public Guid PaymentId { get; init; }
    public Guid OrderId { get; init; }
    public Guid UserId { get; init; }
    public PaymentProvider Provider { get; init; }
    public Money Amount { get; init; }
    public DateTime PaidAt { get; init; }
    public string ProviderPaymentId { get; init; }
    public string? ProviderEventId { get; init; }
}
```

**Consumers:** OrderService should consume this event to transition order to "Paid" status (not yet implemented)

#### PaymentFailedEvent

Domain event published when payment fails via webhook (Status=Failed).

**Event Structure:**
```csharp
public class PaymentFailedEvent : IDomainEvent
{
    public Guid PaymentId { get; init; }
    public Guid OrderId { get; init; }
    public Guid UserId { get; init; }
    public PaymentProvider Provider { get; init; }
    public string Reason { get; init; }
    public string? ProviderErrorCode { get; init; }
    public string? ProviderEventId { get; init; }
}
```

**Consumers:** OrderService should consume this event to mark order as "Failed" (not yet implemented)

### ConsumedEvents

PaymentService does NOT currently consume events from other services.

## DataStorage

### Database: PostgreSQL

**Database Name:** `leadsheet_payments`

**Connection String Pattern:**
```
Host={Database:Host};Port={Database:Port};Database={Database:Database};Username={Database:Username};Password={Database:Password}
```

### Entity Models

#### Payment (Aggregate Root)
```csharp
public sealed class Payment
{
    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid UserId { get; private set; }
    public PaymentProvider Provider { get; private set; }
    public string ProviderPaymentId { get; private set; }
    public Money Amount { get; private set; }
    public PaymentStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? ProcessingAt { get; private set; }
    public DateTime? PaidAt { get; private set; }
    public string? FailureReason { get; private set; }
    public string? ProviderErrorCode { get; private set; }
    public string? ProviderEventId { get; private set; }
    public Dictionary<string, string> Metadata { get; private set; }
    
    // Domain methods
    public static Payment Create(...);
    public void MarkAsProcessing();
    public void MarkAsSucceeded(string? providerEventId);
    public void MarkAsFailed(string reason, string? providerErrorCode, string? providerEventId);
    public void MarkAsCancelled(string reason);
    public void AddMetadata(string key, string value);
    public bool IsProcessedByEvent(string providerEventId);
}
```

**Domain Business Rules:**
- One payment per order (enforced by OrderId uniqueness)
- Status transitions are explicit and validated
- Webhook idempotency via ProviderEventId tracking
- Cannot mark succeeded payment as failed
- Cannot cancel succeeded payment

#### Money (Value Object)
```csharp
public sealed class Money
{
    public long AmountInCents { get; private set; }
    public string Currency { get; private set; }
    
    public static Money FromCents(long amountInCents, string currency);
    public static Money FromDecimal(decimal amount, string currency);
    public decimal ToDecimal();
}
```

### Database Schema

Tables:
- `Payments`: Payment transactions with provider integration
  - Columns: Id, OrderId, UserId, Provider, ProviderPaymentId, AmountInCents, Currency, Status, CreatedAt, ProcessingAt, PaidAt, FailureReason, ProviderErrorCode, ProviderEventId, Metadata (JSON)
  - Indexes: OrderId (unique), ProviderPaymentId (unique), UserId, Status

## AuthenticationAndAuthorization

### JWT Authentication

**Configuration:**
```csharp
.AddAuthentication("Bearer")
    .AddJwtBearer("Bearer", options =>
    {
        options.Authority = builder.Configuration["Authentication:Authority"];
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.Audience = "payment-api";
    });
```

### Authorization Rules

- **Public Endpoints**: POST /api/payments/webhooks/{provider} (signature-verified, not JWT-authenticated)
- **Authenticated Endpoints**: All payment CRUD operations
- **No Admin Override**: Not implemented

### Webhook Security

Webhook endpoints do NOT require JWT authentication but verify provider signatures:

**Stripe Signature Verification:**
```csharp
var webhookEvent = await paymentProvider.VerifyAndParseWebhookAsync(
    requestBody, 
    signatureHeader, 
    webhookSecret);

if (webhookEvent == null)
    return BadRequest("Invalid webhook signature");
```

**Critical Security Rule:** ONLY webhook-verified events can mark payment as succeeded. Client-side success notifications are ignored.

## InterServiceCommunication

### Outbound Calls

#### Stripe API
- **Endpoint:** Stripe REST API
- **Purpose:** Create PaymentIntents, manage payment methods
- **Authentication:** Stripe API secret key

**Stripe SDK Configuration:**
```csharp
StripeConfiguration.ApiKey = configuration["STRIPE_SECRET_KEY"];
```

### Inbound Calls

PaymentService receives requests from:
- **ApiGateway**: All client payment requests routed through gateway
- **OrderService**: Payment creation during order checkout
- **Stripe**: Webhook notifications (payment.succeeded, payment.failed, etc.)

### Domain Event Publishing

**Known Limitation:** Domain events (PaymentSucceededEvent, PaymentFailedEvent) are published but NOT yet transmitted to RabbitMQ for inter-service coordination. Events remain internal to PaymentService.

## ErrorHandlingAndValidation

### Validation Strategy

FluentValidation for all commands:

```csharp
public class CreatePaymentCommandValidator : AbstractValidator<CreatePaymentCommand>
{
    public CreatePaymentCommandValidator()
    {
        RuleFor(x => x.OrderId)
            .NotEmpty()
            .WithMessage("Order ID is required");
        
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required");
        
        RuleFor(x => x.AmountInCents)
            .GreaterThan(0)
            .WithMessage("Amount must be greater than 0");
        
        RuleFor(x => x.Currency)
            .NotEmpty()
            .Must(BeValidCurrency)
            .WithMessage("Invalid currency code");
    }
}
```

### Error Response Format

**Success:**
```json
{
  "paymentId": "guid",
  "orderId": "guid",
  "provider": "Stripe",
  "providerPaymentId": "pi_1234567890",
  "clientSecret": "pi_1234567890_secret_xyz",
  "status": "Created",
  "amountInCents": 999,
  "currency": "USD",
  "createdAt": "2024-01-15T10:30:00Z"
}
```

**Failure:**
```json
{
  "error": "Payment already exists for order",
  "details": ["Order 123 already has payment 456"]
}
```

### Common Error Scenarios

| Scenario | HTTP Status | Error Message |
|----------|-------------|---------------|
| Payment not found | 404 | "Payment not found" |
| Payment already exists for order | 400 | "Payment already exists for order {orderId}" |
| Invalid webhook signature | 400 | "Invalid webhook signature or payload" |
| Stripe API error | 500 | "Payment provider error: {stripeError}" |
| Invalid status transition | 400 | "Cannot mark payment as {newStatus} from status {currentStatus}" |
| Database error | 500 | "Failed to save payment" |

### Webhook Error Handling

**Idempotency:** Webhooks are idempotent via `ProviderEventId` tracking. Duplicate webhook events are acknowledged without reprocessing.

**Retry Strategy:** 
- Returns 200 OK for successfully processed webhooks
- Returns 400 Bad Request for invalid signatures (no retry)
- Returns 500 Internal Server Error for transient failures (triggers provider retry)

## ConfigurationAndEnvironmentVariables

### Required Environment Variables

| Variable | Development Default | Docker Default | Purpose |
|----------|-------------------|----------------|---------|
| `Database:Host` | localhost | postgres | PostgreSQL hostname |
| `Database:Port` | 5432 | 5432 | PostgreSQL port |
| `Database:Username` | postgres | postgres | PostgreSQL username |
| `Database:Password` | (required) | (required) | PostgreSQL password |
| `Database:Database` | leadsheet_payments | leadsheet_payments | Database name |
| `Authentication:Authority` | http://localhost:5134 | http://userservice:5000 | JWT issuer |
| `STRIPE_SECRET_KEY` | sk_test_... | sk_live_... | Stripe API secret key |
| `STRIPE_WEBHOOK_SECRET` | whsec_... | whsec_... | Stripe webhook signing secret |

### CORS Configuration

**Policy:** `AllowAll`

**Allowed Origins:** All (`*`)

**Allowed Methods:** All

**Allowed Headers:** All

**Known Security Issue:** Production should restrict CORS to specific frontend origins

### Database Migration

**Development:** Automatic migration on startup
```csharp
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
    await dbContext.Database.MigrateAsync();
}
```

## KnownLimitations

1. **No Domain Event Integration**: Domain events (PaymentSucceededEvent, PaymentFailedEvent) are published but NOT transmitted to RabbitMQ. OrderService cannot react to payment status changes.

2. **Single Provider**: Only Stripe is implemented. PayPal, Apple Pay, Google Pay are not yet supported despite provider abstraction layer.

3. **No Refund Support**: Refunds, partial refunds, and chargebacks are not implemented.

4. **No Payment Method Storage**: Does not store payment method details. Each payment requires new payment method entry.

5. **No Subscription Support**: Recurring payments and subscription billing not implemented.

6. **No Multi-Currency Conversion**: Payments must be in the order's original currency. No automatic conversion.

7. **No Payment History Pagination**: GetPayments endpoint not implemented. Cannot list user's payment history.

8. **No Webhook Retry Management**: Failed webhook processing returns 500 but does not track retry attempts or dead-letter failed webhooks.

9. **No Payment Intent Cancellation**: Cannot cancel pending payment intents. Customers must let them expire (24 hours).

10. **Overly Permissive CORS**: Production uses AllowAll CORS policy instead of restricting to specific frontend origins.

11. **No Fraud Detection**: No integration with Stripe Radar or other fraud prevention systems.

12. **No 3D Secure Enforcement**: Relies on Stripe default 3DS rules. No manual Strong Customer Authentication (SCA) enforcement.
