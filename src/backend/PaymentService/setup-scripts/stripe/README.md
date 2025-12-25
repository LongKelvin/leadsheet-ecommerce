# Stripe Webhook Setup Scripts

**One-command local webhook testing with Docker.**

## Quick Start

**Windows:**
```powershell
.\run-stripe-webhook.ps1
```

**Linux/macOS:**
```bash
chmod +x run-stripe-webhook.sh
./run-stripe-webhook.sh
```

## What This Does

1. Pulls Stripe CLI Docker image (automatic, first run only)
2. Authenticates with Stripe (opens browser on first run)
3. Starts webhook listener container
4. Forwards Stripe events to local PaymentService
5. Displays webhook signing secret for `.env.local`

## Configuration

Copy `.env.example` to `.env` if you need custom settings:

```bash
cp .env.example .env
```

Default values (work for standard setup):
- **WEBHOOK_ENDPOINT**: `https://localhost:5141/api/webhooks/stripe`
- **CONTAINER_NAME**: `leadsheet-stripe-cli`
- **VOLUME_NAME**: `stripe-cli-config`

## First Run

On first execution, the script will:
1. Open your browser for Stripe authentication
2. Prompt you to login with your Stripe account
3. Generate a webhook signing secret

**Copy the signing secret** to your root `.env.local`:

```bash
# .env.local (project root)
STRIPE_WEBHOOK_SECRET=whsec_xxxxxxxxxxxxxxxxxxxxx
```

Restart PaymentService after updating `.env.local`.

## Stopping the Listener

Press `Ctrl+C` in the terminal running the script.

The container continues running in the background. To fully stop:

```bash
docker stop leadsheet-stripe-cli
```

## Restarting

Just run the script again:

```bash
.\run-stripe-webhook.ps1  # Windows
./run-stripe-webhook.sh   # Linux/macOS
```

Authentication persists - no browser login required on subsequent runs.

## Cleanup

Remove container and config volume:

**Windows:**
```powershell
docker stop leadsheet-stripe-cli
docker rm leadsheet-stripe-cli
docker volume rm stripe-cli-config
```

**Linux/macOS:**
```bash
docker stop leadsheet-stripe-cli && docker rm leadsheet-stripe-cli
docker volume rm stripe-cli-config
```

Next run will require authentication again.

## Advanced Usage

### Custom Webhook Endpoint

**PowerShell:**
```powershell
.\run-stripe-webhook.ps1 -WebhookEndpoint https://localhost:5000/api/webhooks/stripe
```

**Bash:**
```bash
./run-stripe-webhook.sh --endpoint https://localhost:5000/api/webhooks/stripe
```

### Force Cleanup and Restart

**PowerShell:**
```powershell
.\run-stripe-webhook.ps1 -StopExisting
```

**Bash:**
```bash
./run-stripe-webhook.sh --stop-existing
```

### View Logs Without Restarting

```bash
docker logs -f leadsheet-stripe-cli
```

### Trigger Test Events

Access container shell:

```bash
docker exec -it leadsheet-stripe-cli /bin/sh
```

Trigger events:

```bash
# Inside container
stripe trigger payment_intent.succeeded
stripe trigger payment_intent.payment_failed
stripe trigger charge.refunded
```

## Troubleshooting

### Container Already Running

Error: `Container 'leadsheet-stripe-cli' already running`

**Solution:** Run with cleanup flag:
```bash
.\run-stripe-webhook.ps1 -StopExisting  # Windows
./run-stripe-webhook.sh --stop-existing # Linux/macOS
```

### Authentication Expired

Error: `Authentication required`

**Solution:** Remove config volume:
```bash
docker volume rm stripe-cli-config
```

Rerun script - will prompt for browser login again.

### Port Conflicts

Error: `Connection refused` or webhook events not reaching PaymentService

**Solution:**
1. Verify PaymentService is running: `curl https://localhost:5141/health`
2. Check firewall allows localhost traffic
3. Update `.env` with correct port if using non-standard configuration

### Docker Not Running

Error: `Docker daemon not running`

**Solution:** Start Docker Desktop and wait for it to fully start.

## Architecture

```
Stripe Cloud (Test Mode)
    ↓ HTTPS tunnel
Docker Container (stripe/stripe-cli)
    ↓ HTTP localhost
PaymentService (:5141/api/webhooks/stripe)
    ↓ Validates signature
Webhook Handler → RabbitMQ Events → OrderService
```

## Security

- Container runs with minimal permissions
- Authentication token stored in Docker volume (not in repo)
- Webhook signing secret is developer-specific
- Never commit `.env` or `.env.local` files

## Integration

This setup integrates with:
- **PaymentService**: Receives webhook events
- **OrderService**: Consumes payment events via RabbitMQ
- **Stripe Dashboard**: View event history and test data

## Documentation

Full documentation: [`../docs/stripe-webhook-local-setup.md`](../../docs/stripe-webhook-local-setup.md)

## Support

- **Script Issues**: Check Docker logs: `docker logs leadsheet-stripe-cli`
- **Webhook Issues**: Check PaymentService logs for signature validation errors
- **Stripe Issues**: Visit [Stripe Dashboard Events](https://dashboard.stripe.com/test/events)
