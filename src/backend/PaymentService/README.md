# PaymentService

Payment processing microservice for LeadSheet E-Commerce platform with Stripe integration.

## Architecture

This service follows **Clean Architecture** with **CQRS** pattern:

```
PaymentService.Api           (HTTP endpoints, webhooks)
    ↓
PaymentService.Application   (Commands, Queries, DTOs, Interfaces)
    ↓
PaymentService.Domain        (Entities, Value Objects, Events)
    ↓
PaymentService.Infrastructure (Database, Stripe, RabbitMQ)
```

## Key Features

- **Webhook-driven**: Payment status updates come from Stripe webhooks, not polling
- **Event-based**: Publishes integration events (PaymentSucceeded, PaymentFailed) via RabbitMQ
- **Provider-agnostic**: Abstraction layer allows adding PayPal, Square, etc. later
- **Idempotent**: Webhook events are deduplicated using provider event IDs
- **Clean Architecture**: Domain has no external dependencies (no Stripe SDK in domain)

## Business Rules

⚠️ **Important**: Free ($0) orders are handled entirely by OrderService and must NOT call PaymentService.

## API Endpoints

### Create Payment
```http
POST /api/payments
Authorization: Bearer {jwt_token}
Content-Type: application/json

{
  "orderId": "guid",
  "userId": "guid",
  "amount": 999,
  "currency": "USD",
  "provider": "Stripe",
  "description": "Purchase of Autumn Leaves leadsheet",
  "metadata": { "key": "value" }
}

Response 201:
{
  "paymentId": "guid",
  "clientSecret": "pi_xxx_secret_yyy",
  "status": "Created",
  "amount": 999,
  "currency": "USD"
}
```

### Get Payment
```http
GET /api/payments/{id}
Authorization: Bearer {jwt_token}

Response 200:
{
  "id": "guid",
  "orderId": "guid",
  "userId": "guid",
  "amount": 999,
  "currency": "USD",
  "status": "Succeeded",
  "provider": "Stripe",
  "providerPaymentId": "pi_xxx",
  "createdAt": "2024-01-15T10:30:00Z",
  "updatedAt": "2024-01-15T10:31:00Z"
}
```

### Get Payment by Order
```http
GET /api/payments/order/{orderId}
Authorization: Bearer {jwt_token}
```

### Stripe Webhook (No Authentication)
```http
POST /api/payments/webhooks/stripe
Stripe-Signature: t=xxx,v1=yyy

{
  "id": "evt_xxx",
  "type": "payment_intent.succeeded",
  "data": { ... }
}

Response 200:
{
  "message": "Webhook processed successfully."
}
```

## Configuration

### Environment Variables

Copy `.env.example` to `.env` and fill in actual values:

```bash
# Database
POSTGRES_HOST=localhost
POSTGRES_PORT=5432
POSTGRES_DB=leadsheet_payments
POSTGRES_USER=postgres
POSTGRES_PASSWORD=your_password

# RabbitMQ
RABBITMQ_HOST=localhost
RABBITMQ_PORT=5672
RABBITMQ_USER=guest
RABBITMQ_PASSWORD=guest

# Stripe
STRIPE_SECRET_KEY=sk_test_your_key
STRIPE_WEBHOOK_SECRET=whsec_your_secret
```

### User Secrets (Local Development)

```bash
cd PaymentService.Api
dotnet user-secrets init
dotnet user-secrets set "Stripe:ApiKey" "sk_test_your_key"
dotnet user-secrets set "Stripe:WebhookSecret" "whsec_your_secret"
dotnet user-secrets set "Database:Password" "your_password"
```

## Database Setup

### Run Migrations

```bash
# From PaymentService directory
cd PaymentService.Api
dotnet ef migrations add InitialCreate --project ../PaymentService.Infrastructure --startup-project .
dotnet ef database update --project ../PaymentService.Infrastructure --startup-project .
```

### Database Schema

The service uses a single `payments` table:

- **id**: UUID primary key
- **order_id**: UUID, unique index (one payment per order)
- **user_id**: UUID
- **amount_in_cents**: Integer (always > 0)
- **currency**: String (USD, EUR, etc.)
- **status**: Enum (Created, Processing, Succeeded, Failed, Cancelled)
- **provider**: Enum (Stripe, PayPal, Square)
- **provider_payment_id**: String, unique index (e.g., pi_xxx)
- **provider_event_id**: String (for webhook idempotency)
- **metadata**: JSONB (flexible key-value storage)
- **created_at**: Timestamp
- **updated_at**: Timestamp

## Stripe Integration

### 🚀 Quick Start: Local Webhook Testing (Docker-Based)

**One-command setup** for local webhook testing (no Stripe CLI installation required):

**Windows:**
```powershell
.\setup-scripts\stripe\run-stripe-webhook.ps1
```

**Linux/macOS:**
```bash
./setup-scripts/stripe/run-stripe-webhook.sh
```

**What this does:**
- Runs Stripe CLI in Docker container (automatic)
- Handles Stripe authentication (browser opens on first run)
- Forwards webhooks from Stripe Cloud to local PaymentService
- Displays webhook signing secret for `.env.local`
- Streams real-time webhook logs

**After first run:**
1. Copy the `whsec_xxx` secret displayed
2. Add to root `.env.local`: `STRIPE_WEBHOOK_SECRET=whsec_xxxxxxxxxxxxx`
3. Restart PaymentService

**Complete documentation**: [`docs/stripe-webhook-local-setup.md`](docs/stripe-webhook-local-setup.md)

### Trigger Test Events

```powershell
# Windows
.\setup-scripts\stripe\trigger-webhook-event.ps1 -Event payment_intent.succeeded

# Linux/macOS
./setup-scripts/stripe/trigger-webhook-event.sh --event payment_intent.succeeded
```

### Validate Integration

```powershell
.\setup-scripts\stripe\validate-webhook-integration.ps1
```

Validates:
- Docker and Stripe CLI setup
- PaymentService availability
- Webhook signing secret configuration
- RabbitMQ and PostgreSQL connectivity
- End-to-end event processing

### Production Webhook Setup

1. Go to [Stripe Dashboard > Webhooks](https://dashboard.stripe.com/test/webhooks)
2. Add endpoint: `https://your-domain.com/api/webhooks/stripe`
3. Select events:
   - `payment_intent.succeeded`
   - `payment_intent.payment_failed`
   - `payment_intent.canceled`
   - `charge.refunded`
4. Copy webhook signing secret to production environment variables

## Integration Events

The service publishes these events to RabbitMQ when webhooks are processed:

### PaymentSucceededIntegrationEvent
```json
{
  "payment_id": "guid",
  "order_id": "guid",
  "user_id": "guid",
  "amount": 999,
  "currency": "USD",
  "provider": "Stripe",
  "provider_payment_id": "pi_xxx",
  "succeeded_at": "2024-01-15T10:31:00Z"
}
```

### PaymentFailedIntegrationEvent
```json
{
  "payment_id": "guid",
  "order_id": "guid",
  "user_id": "guid",
  "amount": 999,
  "currency": "USD",
  "provider": "Stripe",
  "provider_payment_id": "pi_xxx",
  "failure_reason": "card_declined",
  "failed_at": "2024-01-15T10:31:00Z"
}
```

**Subscribers**: OrderService listens to these events to update order status and trigger fulfillment.

## Running the Service

### Development

```bash
# Start infrastructure (PostgreSQL, RabbitMQ)
docker-compose -f devops/docker-compose.infrastructure.yaml up -d

# Run the service
cd src/backend/PaymentService/PaymentService.Api
dotnet run
```

Service will be available at: `https://localhost:5000`

### Docker

```bash
# Build and run with Docker Compose
docker-compose -f devops/docker-compose.yaml --profile payment up -d
```

## Testing

### Unit Tests

```bash
cd src/tests/PaymentService.Tests
dotnet test
```

### Integration Tests

```bash
cd src/tests/PaymentService.IntegrationTests
dotnet test
```

### Manual Testing with cURL

```bash
# Create a payment
curl -X POST https://localhost:5000/api/payments \
  -H "Authorization: Bearer YOUR_JWT_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "orderId": "550e8400-e29b-41d4-a716-446655440000",
    "userId": "01982c52-1b5b-7640-b2a3-bc85df45e9ff",
    "amount": 999,
    "currency": "USD",
    "provider": "Stripe",
    "description": "Test payment"
  }'

# Get payment status
curl https://localhost:5000/api/payments/{paymentId} \
  -H "Authorization: Bearer YOUR_JWT_TOKEN"
```

## Security

- **Webhook verification**: Stripe webhooks are verified using signature validation
- **No authentication on webhooks**: Webhooks don't use JWT because they come from Stripe's servers
- **Signature validation**: Prevents replay attacks and unauthorized webhook calls
- **Idempotency**: Duplicate webhook events are safely ignored using `provider_event_id`
- **Secrets management**: Never commit API keys - use environment variables or user secrets

## Monitoring

- **Health checks**: `/health` endpoint for liveness probes
- **Structured logging**: Serilog with JSON output
- **Metrics**: Payment creation rate, success rate, failure rate
- **Alerts**: Set up alerts for high failure rates or webhook processing errors

## Troubleshooting

### Payment creation fails with "Payment already exists"
- One payment per order is allowed. Check if OrderService already created a payment for this order.

### Webhook signature verification fails
- Ensure `STRIPE_WEBHOOK_SECRET` matches the secret from Stripe Dashboard.
- Check that you're using the raw request body (not parsed JSON) for signature verification.

### Payment stuck in "Created" status
- Webhooks may be delayed or failing. Check Stripe Dashboard > Events.
- Ensure webhook endpoint is publicly accessible (not localhost).
- Use Stripe CLI for local testing: `stripe listen --forward-to localhost:5000/api/payments/webhooks/stripe`

### Integration events not publishing
- Check RabbitMQ connection settings in appsettings.json.
- Verify RabbitMQ is running: `docker ps | grep rabbitmq`
- Check logs for MassTransit connection errors.

## Adding New Payment Providers

To add PayPal, Square, or other providers:

1. Create `PayPalPaymentProvider.cs` in `Infrastructure/Providers/PayPal/`
2. Implement `IPaymentProvider` interface
3. Register in `DependencyInjection.cs`:
   ```csharp
   services.AddScoped<IPaymentProvider, PayPalPaymentProvider>();
   ```
4. Update `PaymentProvider` enum in Domain
5. No changes needed in Domain or Application layers (provider-agnostic)

## License

Proprietary - LeadSheet E-Commerce Platform
