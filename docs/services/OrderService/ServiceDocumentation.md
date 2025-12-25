# OrderService Documentation

## ServiceOverview

OrderService manages order creation, lifecycle tracking, and email delivery coordination for the LeadSheet E-commerce platform. It implements event sourcing with a CQRS read model for queries, orchestrates cross-service data gathering from LeadService and UserService, and currently includes mock payment processing for MVP testing.

**Technology Stack:**
- ASP.NET Core 9.0
- Entity Framework Core 9.0
- PostgreSQL 15
- MediatR (CQRS)
- FluentValidation
- Event Sourcing pattern
- RabbitMQ (planned for integration events)

**Running Environment:**
- Development HTTP: `http://localhost:5094`
- Docker: `http://orderservice:5003`

## ResponsibilitiesAndBoundaries

### Core Responsibilities
- Order creation with denormalized data (event sourced)
- Order lifecycle management (Pending → Completed/Failed)
- Cross-service data orchestration (LeadService, UserService)
- Mock payment processing (MVP only - will integrate with PaymentService)
- Email delivery coordination
- Order query optimization via read model

### Boundary Rules
- Does NOT manage leadsheets (delegates to LeadService)
- Does NOT manage users (delegates to UserService)
- Does NOT store actual files (delegates to FileStorageService)
- Does NOT process real payments yet (mock logic for MVP testing)
- Owns order aggregate lifecycle, event sourcing, and read model only

## Architecture

### Event Sourcing + CQRS Pattern

```
Event Store (Write Model)      Read Model (Query Optimization)
├── OrderCreatedEvent           ├── OrderReadModel (PostgreSQL)
├── OrderCompletedEvent         │   ├── Id
├── OrderFailedEvent            │   ├── UserId
└── (event stream per order)    │   ├── LeadSheetId
                                │   ├── Status
                                │   ├── Price
                                │   ├── UserEmail
                                │   ├── LeadSheetTitle
                                │   └── EmailSent
```

**Event Sourcing Benefits:**
- Complete order history audit trail
- State can be rebuilt from events
- Temporal queries (order state at any point in time)
- Domain events as first-class citizens

### Order Lifecycle State Machine

```
Pending → Completed (payment succeeded, file delivered)
   ↓
 Failed (payment declined, processing error)
```

**Status Definitions:**
- **Pending**: Order created, awaiting payment confirmation
- **Completed**: Payment successful, delivery files created, email sent
- **Failed**: Payment failed or order processing error

### MVP Mock Payment Flow

```
1. Client → POST /api/orders (CreateOrderCommand)
2. OrderService fetches leadsheet from LeadService
3. OrderService fetches user from UserService (if not anonymous)
4. OrderService creates Order aggregate with denormalized data
5. OrderService saves to event store + read model
6. OrderService publishes OrderCreatedIntegrationEvent
7. Background task simulates payment (2 second delay)
8. If price <= $50 → CompleteOrderCommand (success)
9. If price > $50 → FailOrderCommand (simulated decline)
10. Order status updated via event sourcing
```

**PRODUCTION FLOW (future):**
```
1. OrderService → PaymentService: Create payment
2. PaymentService → Client: Return clientSecret
3. Client completes payment with Stripe
4. Stripe → PaymentService: Webhook (payment.succeeded)
5. PaymentService → OrderService: PaymentSucceededEvent (RabbitMQ)
6. OrderService → FileStorageService: Generate delivery file
7. OrderService → EmailService: Send delivery email
```

## ApiEndpoints

### Order Operations

| Method | Path | Auth Required | Description |
|--------|------|---------------|-------------|
| POST | `/api/orders` | Optional | Create order (supports anonymous) |
| GET | `/api/orders/{id}` | Yes | Get order by ID (owner only) |
| GET | `/api/orders` | Yes | Get user's orders (paginated) |
| POST | `/api/orders/{id}/complete` | Internal | Mark order as completed (webhook/background) |
| POST | `/api/orders/{id}/fail` | Internal | Mark order as failed (webhook/background) |

### Health Check

| Method | Path | Auth Required | Description |
|--------|------|---------------|-------------|
| GET | `/health` | No | Service health status |
| GET | `/health/ready` | No | Service readiness check |
| GET | `/health/live` | No | Service liveness check |

## CommandsAndQueries

### Order Commands

#### CreateOrderCommand
```csharp
public sealed record CreateOrderCommand : IRequest<Guid>
{
    public Guid? UserId { get; init; }
    public Guid LeadSheetId { get; init; }
    public decimal Price { get; init; }
    public string Currency { get; init; }
    public string UserEmail { get; init; }
    public string UserFullName { get; init; }
    public bool IsAnonymousUser { get; init; }
}
```

**Validation Rules:**
- LeadSheetId: Required, cannot be empty GUID
- Price: Must be >= 0
- Currency: Required, max 3 characters (USD, EUR, GBP)
- UserEmail: Required, must be valid email format
- UserFullName: Required if not anonymous

**Handler:** `CreateOrderCommandHandler`
- Fetches leadsheet details from LeadService via `ILeadServiceClient`
- Fetches user details from UserService via `IUserServiceClient` (if not anonymous)
- Creates Order aggregate with denormalized data
- Saves to event store via `IOrderRepository`
- Creates read model via `IOrderReadModelRepository`
- Publishes OrderCreatedIntegrationEvent
- **MVP ONLY**: Spawns background task to simulate payment processing
  - Delay: 2 seconds
  - Success: Price <= $50 → CompleteOrderCommand
  - Failure: Price > $50 → FailOrderCommand
- Returns orderId (Guid)

**Cross-Service Clients:**
```csharp
public interface ILeadServiceClient
{
    Task<LeadSheetInfoDto?> GetLeadSheetInfoAsync(Guid leadSheetId, CancellationToken cancellationToken);
}

public interface IUserServiceClient
{
    Task<UserInfoDto?> GetUserInfoAsync(Guid userId, CancellationToken cancellationToken);
}
```

#### CompleteOrderCommand
```csharp
public sealed record CompleteOrderCommand : IRequest<Unit>
{
    public Guid OrderId { get; init; }
    public Guid DeliveryFileId { get; init; }
    public string DeliveryFileUrl { get; init; }
    public DateTime DeliveryFileExpiresAt { get; init; }
}
```

**Handler:** `CompleteOrderCommandHandler`
- Loads Order aggregate from event store
- Calls `order.Complete(...)` domain method
- Persists OrderCompletedEvent to event store
- Updates read model status
- Publishes OrderCompletedIntegrationEvent
- Triggers email delivery (future integration)

**Domain Method:**
```csharp
public void Complete(Guid deliveryFileId, string deliveryFileUrl, DateTime deliveryFileExpiresAt)
{
    if (Status != OrderStatus.Pending)
        throw new InvalidOrderStateException(...);
    
    var @event = new OrderCompletedEvent { ... };
    Apply(@event);
    _uncommittedEvents.Add(@event);
}
```

#### FailOrderCommand
```csharp
public sealed record FailOrderCommand : IRequest<Unit>
{
    public Guid OrderId { get; init; }
    public string FailureReason { get; init; }
}
```

**Handler:** `FailOrderCommandHandler`
- Loads Order aggregate from event store
- Calls `order.Fail(failureReason)` domain method
- Persists OrderFailedEvent to event store
- Updates read model status
- Publishes OrderFailedIntegrationEvent
- Logs failure for admin notification

### Order Queries

#### GetOrderByIdQuery
```csharp
public sealed record GetOrderByIdQuery : IRequest<OrderDto?>
{
    public Guid OrderId { get; init; }
    public Guid RequestingUserId { get; init; }
}
```

**Handler:** `GetOrderByIdQueryHandler`
- Queries OrderReadModel by ID
- Validates requesting user owns order
- Returns OrderDto or null if not found/unauthorized

#### GetUserOrdersQuery
```csharp
public sealed record GetUserOrdersQuery : IRequest<PagedResultDto<OrderDto>>
{
    public Guid UserId { get; init; }
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}
```

**Handler:** `GetUserOrdersQueryHandler`
- Queries OrderReadModel filtered by UserId
- Orders by CreatedAt DESC (newest first)
- Returns paginated results with total count

## Events

### PublishedEvents

#### OrderCreatedEvent (Domain Event)

Raised when order is created.

**Event Structure:**
```csharp
public class OrderCreatedEvent : IDomainEvent
{
    public Guid OrderId { get; init; }
    public Guid? UserId { get; init; }
    public Guid LeadSheetId { get; init; }
    public decimal Price { get; init; }
    public string Currency { get; init; }
    public string UserEmail { get; init; }
    public string UserFullName { get; init; }
    public bool IsAnonymousUser { get; init; }
    public string LeadSheetTitle { get; init; }
    public string? LeadSheetComposer { get; init; }
    public DateTime OccurredAt { get; init; }
}
```

**Integration Event:** `OrderCreatedIntegrationEvent`
- Published to RabbitMQ (planned)
- Consumed by: Analytics service, Email service

#### OrderCompletedEvent (Domain Event)

Raised when order is completed.

**Event Structure:**
```csharp
public class OrderCompletedEvent : IDomainEvent
{
    public Guid OrderId { get; init; }
    public DateTime CompletedAt { get; init; }
    public Guid DeliveryFileId { get; init; }
    public string DeliveryFileUrl { get; init; }
    public DateTime DeliveryFileExpiresAt { get; init; }
}
```

**Integration Event:** `OrderCompletedIntegrationEvent`
- Published to RabbitMQ (planned)
- Consumed by: Email service (delivery notification), Analytics service

#### OrderFailedEvent (Domain Event)

Raised when order fails.

**Event Structure:**
```csharp
public class OrderFailedEvent : IDomainEvent
{
    public Guid OrderId { get; init; }
    public string FailureReason { get; init; }
    public DateTime FailedAt { get; init; }
}
```

**Integration Event:** `OrderFailedIntegrationEvent`
- Published to RabbitMQ (planned)
- Consumed by: Email service (failure notification), Analytics service

### ConsumedEvents

**PLANNED (not yet implemented):**
- `PaymentSucceededIntegrationEvent` from PaymentService → CompleteOrderCommand
- `PaymentFailedIntegrationEvent` from PaymentService → FailOrderCommand
- `FileCreatedIntegrationEvent` from FileStorageService → Update delivery file reference

## DataStorage

### Database: PostgreSQL

**Database Name:** `leadsheet_orders`

**Connection String:** Built via `EnvLoader` from environment variables

### Data Models

#### Order (Event Sourced Aggregate)

Not persisted as table - rebuilt from events.

```csharp
public sealed class Order
{
    public Guid Id { get; private set; }
    public Guid? UserId { get; private set; }
    public Guid LeadSheetId { get; private set; }
    public decimal Price { get; private set; }
    public string Currency { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public string? FailureReason { get; private set; }
    
    // Denormalized email delivery data
    public string UserEmail { get; private set; }
    public string UserFullName { get; private set; }
    public bool IsAnonymousUser { get; private set; }
    public string LeadSheetTitle { get; private set; }
    public string? LeadSheetComposer { get; private set; }
    
    // Delivery file references
    public Guid? DeliveryFileId { get; private set; }
    public string? DeliveryFileUrl { get; private set; }
    public DateTime? DeliveryFileExpiresAt { get; private set; }
    
    // Event sourcing metadata
    public int Version { get; private set; }
    public IReadOnlyCollection<IDomainEvent> UncommittedEvents { get; }
}
```

#### OrderReadModel (Query Optimization)

Persisted table for fast queries.

```csharp
public class OrderReadModel
{
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }
    public Guid LeadSheetId { get; set; }
    public decimal Price { get; set; }
    public string Currency { get; set; }
    public string Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? FailureReason { get; set; }
    
    // Denormalized data for fast display
    public string UserEmail { get; set; }
    public string UserFullName { get; set; }
    public bool IsAnonymousUser { get; set; }
    public string LeadSheetTitle { get; set; }
    public string LeadSheetComposer { get; set; }
    
    // Email delivery tracking
    public bool EmailSent { get; set; }
    public int EmailDeliveryAttempts { get; set; }
    public DateTime? EmailSentAt { get; set; }
    
    // Delivery file references
    public Guid? DeliveryFileId { get; set; }
    public string? DeliveryFileUrl { get; set; }
    public DateTime? DeliveryFileExpiresAt { get; set; }
}
```

### Database Schema

Tables:
- `OrderEvents`: Event store for event sourcing
  - Columns: EventId, AggregateId, EventType, EventData (JSON), Version, CreatedAt
  - Indexes: AggregateId + Version (unique), CreatedAt
  
- `OrderReadModels`: Query-optimized read model
  - Columns: Id, UserId, LeadSheetId, Price, Currency, Status, CreatedAt, CompletedAt, FailureReason, UserEmail, UserFullName, IsAnonymousUser, LeadSheetTitle, LeadSheetComposer, EmailSent, EmailDeliveryAttempts, EmailSentAt, DeliveryFileId, DeliveryFileUrl, DeliveryFileExpiresAt
  - Indexes: UserId, LeadSheetId, Status, CreatedAt

## AuthenticationAndAuthorization

### JWT Authentication

**Configuration:**
```csharp
.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = Environment.GetEnvironmentVariable("OIDC_AUTHORITY") ?? "http://localhost:5134";
        options.RequireHttpsMetadata = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateAudience = false,
            ValidateIssuer = true,
            ValidIssuer = Environment.GetEnvironmentVariable("OIDC_AUTHORITY"),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });
```

### Authorization Rules

- **Anonymous Allowed**: POST /api/orders (supports guest checkout)
- **Authenticated Endpoints**: GET /api/orders/{id}, GET /api/orders (user's orders)
- **Owner Validation**: Users can only view their own orders
- **Internal Endpoints**: CompleteOrder, FailOrder (should be restricted to internal services)

## InterServiceCommunication

### Outbound Calls

#### LeadService
- **Endpoint:** `GET /api/leadsheets/{id}`
- **Purpose:** Fetch leadsheet details (title, composer) for denormalization
- **Authentication:** Bearer token forwarded from client

**HttpClient:** `ILeadServiceClient`

#### UserService
- **Endpoint:** `GET /api/users/{id}`
- **Purpose:** Fetch user details (email, name) for authenticated orders
- **Authentication:** Bearer token forwarded from client

**HttpClient:** `IUserServiceClient`

### Inbound Calls

OrderService receives requests from:
- **ApiGateway**: All client order requests routed through gateway
- **PaymentService**: Payment status webhooks (future integration)
- **Background Tasks**: Mock payment processing (current MVP)

## ErrorHandlingAndValidation

### Validation Strategy

FluentValidation for all commands:

```csharp
public class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.LeadSheetId)
            .NotEmpty()
            .WithMessage("LeadSheet ID is required");
        
        RuleFor(x => x.Price)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Price must be greater than or equal to 0");
        
        RuleFor(x => x.Currency)
            .NotEmpty()
            .MaximumLength(3)
            .WithMessage("Currency must be a 3-character code");
        
        RuleFor(x => x.UserEmail)
            .NotEmpty()
            .EmailAddress()
            .WithMessage("Valid email is required");
        
        RuleFor(x => x.UserFullName)
            .NotEmpty()
            .When(x => !x.IsAnonymousUser)
            .WithMessage("Full name is required for authenticated orders");
    }
}
```

### Error Response Format

**Success:**
```json
{
  "orderId": "guid",
  "status": "Pending",
  "createdAt": "2024-01-15T10:30:00Z"
}
```

**Failure:**
```json
{
  "error": "Validation failed",
  "details": ["LeadSheet ID is required", "Invalid email format"]
}
```

### Common Error Scenarios

| Scenario | HTTP Status | Error Message |
|----------|-------------|---------------|
| Order not found | 404 | "Order not found" |
| Unauthorized access | 403 | "User does not own this order" |
| Invalid status transition | 400 | "Cannot complete order in status {status}" |
| LeadSheet not found | 400 | "LeadSheet {id} not found" |
| User not found | 400 | "User {id} not found" |
| Event sourcing conflict | 409 | "Concurrency conflict detected" |
| Database error | 500 | "Failed to save order" |

### Domain Exception Handling

```csharp
public class InvalidOrderStateException : Exception
{
    public Guid OrderId { get; }
    public string CurrentState { get; }
    public string AttemptedAction { get; }
    
    public InvalidOrderStateException(Guid orderId, string currentState, string attemptedAction, string message)
        : base(message)
    {
        OrderId = orderId;
        CurrentState = currentState;
        AttemptedAction = attemptedAction;
    }
}
```

## ConfigurationAndEnvironmentVariables

### Required Environment Variables

| Variable | Development Default | Docker Default | Purpose |
|----------|-------------------|----------------|---------|
| `OIDC_AUTHORITY` | http://localhost:5134 | http://userservice:5000 | JWT issuer |
| `LeadService:BaseUrl` | http://localhost:5085 | http://leadservice:5001 | LeadService endpoint |
| `UserService:BaseUrl` | http://localhost:5134 | http://userservice:5000 | UserService endpoint |

**Note:** Database connection managed by EnvLoader and Shared.Infrastructure

### CORS Configuration

**Policy:** `AllowAll`

**Allowed Origins:**
- `http://localhost:4200` (Frontend dev)
- `https://localhost:4200` (Frontend HTTPS)
- `http://localhost:5041` (API Gateway)
- `https://localhost:5041` (API Gateway HTTPS)

**Credentials:** Allowed

## KnownLimitations

1. **Mock Payment Processing**: Uses background task with hardcoded logic (price <= $50 = success). Production requires PaymentService integration.

2. **No RabbitMQ Integration**: Domain events published but NOT transmitted to RabbitMQ. Other services cannot consume order lifecycle events.

3. **No Email Delivery**: Email sending stubbed out. Requires integration with email service (SendGrid, AWS SES).

4. **No File Delivery Creation**: Does not request delivery files from FileStorageService. Delivery file references are placeholders.

5. **No Order Cancellation**: Cannot cancel pending orders. Users must wait for timeout or contact support.

6. **No Order Modification**: Cannot update order details after creation (e.g., change quantity, add items).

7. **Single Item Orders**: Only supports one leadsheet per order. No shopping cart or multiple items.

8. **No Order History Export**: Cannot export order history to CSV/PDF for user records.

9. **No Refund Support**: Cannot process refunds or returns via API.

10. **Limited Query Filters**: GetUserOrders only supports basic pagination. No status filter, date range, or search.

11. **Event Store Inefficiency**: Event store stores JSON blobs. No optimized event stream queries or snapshots.

12. **No Webhook Security**: CompleteOrder/FailOrder endpoints not protected. Should require API key or internal-only network.

13. **Synchronous Cross-Service Calls**: LeadService and UserService calls block order creation. Timeouts can fail orders.

14. **No Anonymous Order Tracking**: Anonymous users cannot retrieve order status without email link (not implemented).
