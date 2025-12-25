# PaymentService Quick Start Guide

## Prerequisites
- .NET 10.0 SDK installed
- Docker Desktop running (for infrastructure)
- Stripe account with test API keys

## 1. Start Infrastructure

```powershell
# Navigate to project root
cd c:\WorkLoad\PersonalProject\leadsheet-ecommerce\LeadSheetEcommerce

# Start PostgreSQL and RabbitMQ
docker-compose -f devops/docker-compose.infrastructure.yaml up -d
```

Verify services are running:
- PostgreSQL: `localhost:5432`
- RabbitMQ Management: `http://localhost:15672` (guest/guest)

## 2. Configure Environment

Create `.env` file in PaymentService directory:

```bash
# Database
POSTGRES_HOST=localhost
POSTGRES_PORT=5432
POSTGRES_DB=leadsheet_payments
POSTGRES_USER=postgres
POSTGRES_PASSWORD=postgres

# RabbitMQ
RABBITMQ_HOST=localhost
RABBITMQ_PORT=5672
RABBITMQ_USER=guest
RABBITMQ_PASSWORD=guest

# Stripe Test Keys (get from https://dashboard.stripe.com/test/apikeys)
STRIPE_SECRET_KEY=sk_test_YOUR_KEY_HERE
STRIPE_WEBHOOK_SECRET=whsec_YOUR_SECRET_HERE

# Authentication (use UserService URL)
AUTHENTICATION_AUTHORITY=https://localhost:5001
```

## 3. Run Database Migration

```powershell
cd src\backend\PaymentService\PaymentService.Api

# Apply migration to create database schema
dotnet ef database update
```

Expected output:
```
Build succeeded.
Applying migration '20251219081331_InitialCreate'.
Done.
```

## 4. Run the Service

```powershell
# From PaymentService.Api directory
dotnet run
```

Service will start on `http://localhost:5000` with Swagger UI available at:
`http://localhost:5000/swagger`

## 5. Test Payment Creation

### Get JWT Token (from UserService)
First, authenticate with UserService to get a JWT token:

```powershell
$loginResponse = Invoke-RestMethod -Uri "http://localhost:5001/api/auth/login" `
    -Method POST `
    -ContentType "application/json" `
    -Body '{"email":"test@example.com","password":"Test123!"}'

$token = $loginResponse.data.accessToken
```

### Create Payment

```powershell
$headers = @{
    "Authorization" = "Bearer $token"
    "Content-Type" = "application/json"
}

$body = @{
    orderId = [Guid]::NewGuid().ToString()
    userId = [Guid]::NewGuid().ToString()
    amountInCents = 999
    currency = "USD"
    provider = "Stripe"
    description = "Test payment for lead sheets"
} | ConvertTo-Json

$response = Invoke-RestMethod -Uri "http://localhost:5000/api/payments" `
    -Method POST `
    -Headers $headers `
    -Body $body

Write-Host "Payment Created:"
Write-Host "Payment ID: $($response.data.paymentId)"
Write-Host "Client Secret: $($response.data.clientSecret)"
Write-Host "Status: $($response.data.status)"
```

## 6. Test Webhook Processing

### Install Stripe CLI
Download from: https://stripe.com/docs/stripe-cli

### Forward Webhooks to Local Service

```powershell
# Login to Stripe
stripe login

# Forward webhooks to local endpoint
stripe listen --forward-to http://localhost:5000/api/payments/webhooks/stripe
```

The CLI will output a webhook signing secret. **Copy this secret** and update your `.env` file:
```bash
STRIPE_WEBHOOK_SECRET=whsec_xxx_from_stripe_cli
```

### Trigger Test Webhook Events

In a new terminal:

```powershell
# Test successful payment
stripe trigger payment_intent.succeeded

# Test failed payment
stripe trigger payment_intent.payment_failed

# Test cancelled payment
stripe trigger payment_intent.canceled
```

Watch the PaymentService logs to see webhook processing.

## 7. Verify Database Records

Connect to PostgreSQL and check the payments table:

```powershell
# Using psql
docker exec -it $(docker ps -qf "name=postgres") psql -U postgres -d leadsheet_payments

# Or using pgAdmin
# Connect to localhost:5432, database: leadsheet_payments
```

Query payments:
```sql
SELECT id, order_id, status, amount_in_cents, currency, created_at, paid_at
FROM payments
ORDER BY created_at DESC;
```

## 8. Check RabbitMQ Integration Events

Open RabbitMQ Management: http://localhost:15672

1. Login with guest/guest
2. Navigate to **Queues** tab
3. Look for integration event queues
4. Check message counts to verify events published

## Troubleshooting

### Port Already in Use
```powershell
# Check what's using port 5000
netstat -ano | findstr :5000

# Kill the process (replace PID)
taskkill /PID <process_id> /F
```

### Database Connection Failed
```powershell
# Verify PostgreSQL is running
docker ps | findstr postgres

# Check container logs
docker logs $(docker ps -qf "name=postgres")

# Restart PostgreSQL
docker restart $(docker ps -qf "name=postgres")
```

### Stripe API Errors
- Verify API keys are test keys (start with `sk_test_`)
- Check Stripe Dashboard for payment intent details
- Ensure webhook secret matches Stripe CLI output
- Test API key: `stripe apikeys list`

### Build Errors
```powershell
# Clean and rebuild
dotnet clean
dotnet build
```

### Migration Errors
```powershell
# Remove last migration if needed
dotnet ef migrations remove

# Re-create migration
dotnet ef migrations add InitialCreate
```

## Quick Commands Reference

```powershell
# Start infrastructure
docker-compose -f devops/docker-compose.infrastructure.yaml up -d

# Stop infrastructure
docker-compose -f devops/docker-compose.infrastructure.yaml down

# View service logs
docker logs -f $(docker ps -qf "name=paymentservice")

# Rebuild and run
dotnet build && dotnet run

# Run with specific environment
$env:ASPNETCORE_ENVIRONMENT="Development"; dotnet run

# Create new migration
dotnet ef migrations add <MigrationName>

# Apply migrations
dotnet ef database update

# Revert to previous migration
dotnet ef database update <PreviousMigrationName>
```

## Health Check

```powershell
# Check service health
Invoke-RestMethod -Uri "http://localhost:5000/health"
```

Expected response:
```json
{
  "status": "Healthy",
  "results": {
    "database": {
      "status": "Healthy"
    }
  }
}
```

## Next Steps

1. **Add Unit Tests**: Test domain logic and handlers
2. **Integration Tests**: Test API endpoints end-to-end
3. **Configure Production Stripe**: Get live API keys
4. **Set up Monitoring**: Add Prometheus metrics and Grafana dashboards
5. **Deploy to Staging**: Test in staging environment before production

## Additional Resources

- **Full Documentation**: `PaymentService/README.md`
- **API Endpoints**: `PaymentService/IMPLEMENTATION_COMPLETE.md`
- **Stripe Documentation**: https://stripe.com/docs/api
- **Stripe Testing**: https://stripe.com/docs/testing
- **.NET 10 Preview**: https://dotnet.microsoft.com/en-us/download/dotnet/10.0

---

**Need Help?**
- Check application logs for detailed error messages
- Review `PaymentService/README.md` for troubleshooting
- Consult Stripe Dashboard for payment details
- Test with Stripe CLI for webhook debugging
