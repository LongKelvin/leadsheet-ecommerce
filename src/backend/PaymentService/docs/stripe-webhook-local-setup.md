# Stripe Webhook Local Testing Setup

## Overview

Stripe webhooks are HTTP POST requests sent from Stripe to your application when payment events occur (successful payments, refunds, disputes, etc.). In production, these requests reach your public HTTPS endpoint. Locally, your development environment isn't publicly accessible, so Stripe CLI bridges this gap by creating a tunnel.

**This setup provides production-equivalent webhook testing with zero manual configuration.**

## Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                         STRIPE CLOUD                            │
│  - Test/Live Mode Events                                        │
│  - payment_intent.succeeded                                     │
│  - charge.refunded                                              │
│  - payment_intent.payment_failed                                │
└──────────────────────┬──────────────────────────────────────────┘
                       │
                       │ HTTPS (authenticated tunnel)
                       ▼
         ┌─────────────────────────────┐
         │  STRIPE CLI (Docker)        │
         │  - Receives events          │
         │  - Forwards to localhost    │
         │  - Generates signing secret │
         └──────────┬──────────────────┘
                    │
                    │ HTTP localhost:5141
                    ▼
    ┌───────────────────────────────────────┐
    │  PaymentService                       │
    │  POST /api/webhooks/stripe            │
    │  - Validates signature                │
    │  - Processes event                    │
    │  - Publishes domain events (RabbitMQ) │
    └───────────────────────────────────────┘
```

## Why Docker-Based Stripe CLI?

- **No global installation**: Stripe CLI runs in container
- **Reproducible**: Same environment across all developers
- **Persistent config**: Authentication survives container restarts
- **OS-agnostic**: Works on Windows, macOS, Linux

## Quick Start

### Prerequisites

- Docker Desktop running
- PaymentService configured with Stripe keys in `.env.local`
- PaymentService running on `https://localhost:5141`

### One-Command Setup

**Windows:**
```powershell
.\src\backend\PaymentService\setup-scripts\stripe\run-stripe-webhook.ps1
```

**Linux/macOS:**
```bash
./src/backend/PaymentService/setup-scripts/stripe/run-stripe-webhook.sh
```

This script will:
1. Pull Stripe CLI Docker image (first run only)
2. Authenticate with Stripe (opens browser on first run)
3. Start webhook listener
4. Forward events to `https://localhost:5141/api/webhooks/stripe`
5. Display webhook signing secret for `.env.local`

### Configuration

Create/verify `src/backend/PaymentService/setup-scripts/stripe/.env` (copy from `.env.example`):

```bash
# PaymentService webhook endpoint
WEBHOOK_ENDPOINT=https://localhost:5141/api/webhooks/stripe

# Docker volume for persistent config
STRIPE_CONFIG_VOLUME=stripe-cli-config
```

### Update PaymentService Configuration

After first run, the script outputs a webhook signing secret. Add it to your `.env.local`:

```bash
# .env.local (root directory)
STRIPE_WEBHOOK_SECRET=whsec_xxxxxxxxxxxxxxxxxxxxx
```

Restart PaymentService to load the new secret.

## Supported Events

PaymentService handles these webhook events:

| Event Type | Description | Handler |
|------------|-------------|---------|
| `payment_intent.succeeded` | Payment completed successfully | Publishes `PaymentSucceededEvent` → OrderService |
| `payment_intent.payment_failed` | Payment declined/failed | Publishes `PaymentFailedEvent` → OrderService |
| `charge.refunded` | Refund processed | Updates payment record, notifies user |
| `payment_intent.canceled` | Payment canceled before completion | Updates order status |

## Testing Workflow

### 1. Start Local Webhook Listener

Run the setup script (keeps running in foreground):

```powershell
.\src\backend\PaymentService\setup-scripts\stripe\run-stripe-webhook.ps1
```

Output:
```
✓ Stripe CLI container started
✓ Webhook listener active
✓ Forwarding: Stripe Cloud → https://localhost:5141/api/webhooks/stripe

Webhook Signing Secret (add to .env.local):
whsec_abc123def456...

Ready to receive webhook events.
Press Ctrl+C to stop.
```

### 2. Trigger Test Events

While listener is running, trigger events via Stripe Dashboard or test API calls:

**Create PaymentIntent (normal flow):**
```bash
curl -X POST https://localhost:5141/api/payments/create-payment-intent \
  -H "Content-Type: application/json" \
  -d '{"amount": 5000, "currency": "usd", "orderId": "test-order-123"}'
```

**Trigger webhook directly (Stripe CLI):**
```bash
# From another terminal
docker exec -it leadsheet-stripe-cli stripe trigger payment_intent.succeeded
```

### 3. Verify Event Processing

Check PaymentService logs for:
```
[INFO] Webhook received: payment_intent.succeeded (evt_xxx)
[INFO] Payment processed: PaymentIntent pi_xxx
[INFO] Published PaymentSucceededEvent to RabbitMQ
```

Check OrderService logs for consumer reaction:
```
[INFO] PaymentSucceededConsumer received event for Order xxx
[INFO] Order status updated: PendingPayment → Paid
```

## Troubleshooting

### Webhook Signature Verification Fails

**Symptom:**
```
[ERROR] Stripe webhook signature verification failed
```

**Solution:**
1. Verify `STRIPE_WEBHOOK_SECRET` in `.env.local` matches CLI output
2. Restart PaymentService after updating secret
3. Check webhook endpoint uses correct signing secret in `StripeWebhookController`

### Port Conflicts

**Symptom:**
```
Error: Port 5141 already in use
```

**Solution:**
1. Verify PaymentService is running: `Get-Process | Where-Object {$_.ProcessName -like '*PaymentService*'}`
2. If not running, check `launchSettings.json` port configuration
3. Update `.env` in setup-scripts if using different port

### Docker Container Not Starting

**Symptom:**
```
docker: Error response from daemon: Conflict
```

**Solution:**
```powershell
# Stop existing container
docker stop leadsheet-stripe-cli
docker rm leadsheet-stripe-cli

# Rerun setup script
.\run-stripe-webhook.ps1
```

### Authentication Token Expired

**Symptom:**
```
Error: Authentication required
```

**Solution:**
```powershell
# Remove persisted config
docker volume rm stripe-cli-config

# Rerun setup (will trigger browser login)
.\run-stripe-webhook.ps1
```

### Events Not Reaching PaymentService

**Symptom:**
Stripe CLI shows events forwarded, but PaymentService doesn't log anything.

**Solution:**
1. Verify PaymentService is running: `https://localhost:5141/health`
2. Check firewall allows localhost:5141 traffic
3. Verify webhook endpoint exists: `src/backend/PaymentService/PaymentService.Api/Controllers/StripeWebhookController.cs`
4. Check appsettings SSL/HTTPS configuration

## Event Flow Debugging

Enable detailed logging for webhook processing:

**appsettings.Development.json:**
```json
{
  "Logging": {
    "LogLevel": {
      "PaymentService.Api.Controllers.StripeWebhookController": "Debug",
      "PaymentService.Application.Features.Webhooks": "Debug"
    }
  }
}
```

This logs:
- Raw webhook payload (redacted sensitive data)
- Signature verification steps
- Event handling execution
- RabbitMQ event publishing

## Production Comparison

| Aspect | Local (Stripe CLI) | Production |
|--------|-------------------|------------|
| **Event Source** | Stripe Cloud (test mode) | Stripe Cloud (live mode) |
| **Delivery** | CLI forwards via tunnel | Direct HTTPS POST |
| **Signature** | Generated by CLI | Generated by Stripe |
| **SSL** | localhost HTTPS | Public HTTPS |
| **Secret** | whsec_test_... | whsec_live_... |
| **Event Types** | All test events | All live events |

**Key Point**: Local setup uses real Stripe test events with signature verification. Only the delivery mechanism differs.

## Integration Testing

### End-to-End Payment Flow

1. **Start services:**
   - Infrastructure: `docker-compose --profile infrastructure up -d`
   - PaymentService: `dotnet run` (or F5 in IDE)
   - OrderService: `dotnet run`
   - Stripe webhook listener: `.\run-stripe-webhook.ps1`

2. **Create order:**
   ```bash
   POST /api/orders
   {
     "userId": "user-123",
     "items": [{"productId": "prod-456", "quantity": 1}]
   }
   ```

3. **Initiate payment:**
   ```bash
   POST /api/payments/create-payment-intent
   {
     "orderId": "order-789",
     "amount": 5000
   }
   ```

4. **Complete payment** (use test card in frontend or Stripe Dashboard)

5. **Verify webhook chain:**
   - Stripe CLI logs: Event forwarded
   - PaymentService logs: Webhook received, signature validated
   - RabbitMQ: PaymentSucceededEvent published
   - OrderService logs: Consumer processed event
   - Database: Order status = Paid

### Automated Tests

PaymentService includes integration tests that mock webhook delivery:

```bash
dotnet test src/backend/PaymentService/PaymentService.Tests
```

Tests cover:
- Webhook signature validation (valid/invalid/expired)
- Event deserialization
- Idempotency (duplicate event handling)
- Error scenarios (malformed payload, unsupported events)

## Advanced Usage

### Trigger Specific Events

```bash
# Access running container
docker exec -it leadsheet-stripe-cli /bin/sh

# Trigger specific event
stripe trigger payment_intent.succeeded

# Trigger with custom data
stripe trigger payment_intent.succeeded \
  --override payment_intent:amount=5000 \
  --override payment_intent:currency=usd
```

### View Event History

```bash
# Recent events forwarded by CLI
docker logs leadsheet-stripe-cli --tail 50

# Stripe Dashboard
# https://dashboard.stripe.com/test/events
```

### Multiple Developers

Each developer runs their own Stripe CLI container. Webhook signing secrets are developer-specific. Use git-ignored `.env.local` for secrets.

## Security Notes

- **Never commit** `.env` or `.env.local` files
- **Test mode only**: Stripe CLI uses test API keys
- **Local secrets**: Webhook signing secrets are per-developer
- **Production secrets**: Managed via environment variables (Azure Key Vault, AWS Secrets Manager)

## Script Reference

### run-stripe-webhook.ps1 / .sh

**What it does:**
- Pulls `stripe/stripe-cli:latest` Docker image
- Creates persistent volume `stripe-cli-config`
- Starts container `leadsheet-stripe-cli`
- Runs `stripe listen --forward-to <endpoint>`
- Displays webhook signing secret
- Streams logs to console

**Options:**
Edit `.env` to customize:
- `WEBHOOK_ENDPOINT`: PaymentService webhook URL
- `STRIPE_CONFIG_VOLUME`: Docker volume name

**Stop listener:**
Press `Ctrl+C` or run:
```bash
docker stop leadsheet-stripe-cli
```

## Next Steps

After webhook setup works:
1. Test all supported event types (success, failure, refund)
2. Verify OrderService consumers react correctly
3. Test idempotency (send duplicate events)
4. Review webhook logs for performance
5. Document any custom event handlers added

---

**Documentation Maintained By**: PaymentService Team  
**Last Updated**: December 2025  
**Related Docs**: [Testing-Guide.md](./Testing-Guide.md), [Integration-Guide.md](./Integration-Guide.md)
