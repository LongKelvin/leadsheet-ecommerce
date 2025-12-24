# PaymentService Testing Guide

## Overview

This guide provides test card numbers and scenarios for testing Stripe payment integration in the LeadSheet E-commerce platform. All testing uses **Stripe Test Mode** with test API keys.

**Important**: Never use real card details in test mode. Always use the test cards provided below.

## Quick Start Testing

### Basic Test Flow

1. **Create an order** via OrderService (price > $0)
2. **Receive `clientSecret`** in the response
3. **Navigate to payment page** with the clientSecret
4. **Enter test card details** from tables below
5. **Submit payment** and observe the result

### Test Environment Setup

- **API Keys**: Use test keys from `.env.local` (prefix: `sk_test_...` and `pk_test_...`)
- **Frontend**: `http://localhost:4200/checkout/payment/{orderId}?clientSecret={clientSecret}`
- **Backend**: PaymentService on `https://localhost:5141` (or via Gateway `https://localhost:5041/api/payments`)

## Essential Test Cards

### Successful Payments

| Card Number         | Brand                | CVC          | Expiry      | Use Case                     |
| ------------------- | -------------------- | ------------ | ----------- | ---------------------------- |
| `4242424242424242`  | Visa                 | Any 3 digits | Any future  | Standard successful payment  |
| `5555555555554444`  | Mastercard           | Any 3 digits | Any future  | Mastercard success           |
| `378282246310005`   | American Express     | Any 4 digits | Any future  | Amex success                 |
| `4000056655665556`  | Visa (debit)         | Any 3 digits | Any future  | Debit card success           |

**Example**:
- Card: `4242424242424242`
- Expiry: `12/34`
- CVC: `123`
- Result: Payment succeeds immediately

### Declined Payments

| Card Number         | Decline Reason           | Error Code           | Use Case                        |
| ------------------- | ------------------------ | -------------------- | ------------------------------- |
| `4000000000000002`  | Generic decline          | `card_declined`      | Test general decline handling   |
| `4000000000009995`  | Insufficient funds       | `card_declined`      | Test insufficient funds error   |
| `4000000000009987`  | Lost card                | `card_declined`      | Test lost card decline          |
| `4000000000009979`  | Stolen card              | `card_declined`      | Test stolen card decline        |
| `4000000000000069`  | Expired card             | `expired_card`       | Test expired card handling      |
| `4000000000000127`  | Incorrect CVC            | `incorrect_cvc`      | Test CVC validation (use any CVC) |

**Example**:
- Card: `4000000000009995`
- Expiry: `12/34`
- CVC: `123`
- Result: Payment declined with "insufficient_funds" error

### 3D Secure Authentication

Test Strong Customer Authentication (SCA) flows:

| Card Number         | Behavior                                      | Use Case                          |
| ------------------- | --------------------------------------------- | --------------------------------- |
| `4000002500003155`  | Requires authentication on first use          | Test 3DS challenge flow           |
| `4000002760003184`  | Always requires authentication                | Test mandatory 3DS                |
| `4000003800000446`  | Already authenticated (simulates saved card)  | Test returning customer           |

**Example - 3DS Flow**:
1. Use card `4000002500003155`
2. Submit payment
3. Customer redirected to 3DS challenge page
4. Complete authentication (in test mode, auto-completes)
5. Returned to `return_url` with payment status

### Fraud & Risk Testing

Test Radar fraud detection scenarios:

| Card Number         | Risk Level  | Behavior                                  |
| ------------------- | ----------- | ----------------------------------------- |
| `4100000000000019`  | Highest     | Always blocked by Radar                   |
| `4000000000004954`  | Highest     | Might be blocked depending on settings    |
| `4000000000009235`  | Elevated    | Queued for review (if using Radar Teams) |

### Disputes

Test dispute handling:

| Card Number         | Dispute Type          | Use Case                        |
| ------------------- | --------------------- | ------------------------------- |
| `4000000000000259`  | Fraudulent            | Simulate fraudulent dispute     |
| `4000000000002685`  | Product not received  | Simulate non-delivery dispute   |

**Flow**:
1. Payment succeeds with test card
2. Dispute automatically created in Dashboard
3. Test dispute response workflow

## Testing by Country

### International Cards

| Country              | Card Number         | Brand      | Use Case                     |
| -------------------- | ------------------- | ---------- | ---------------------------- |
| United States (US)   | `4242424242424242`  | Visa       | Domestic payment             |
| United Kingdom (GB)  | `4000008260000000`  | Visa       | Test GBP payments            |
| Canada (CA)          | `4000001240000000`  | Visa       | Test CAD payments            |
| Australia (AU)       | `4000000360000006`  | Visa       | Test AUD payments            |
| Japan (JP)           | `4000003920000003`  | Visa       | Test JPY payments            |
| Singapore (SG)       | `4000007020000003`  | Visa       | Test SGD payments (relevant for merchant) |

## Testing Refunds

### Asynchronous Refund Behavior

| Card Number         | Behavior                                           |
| ------------------- | -------------------------------------------------- |
| `4000000000007726`  | Refund starts as `pending`, then succeeds          |
| `4000000000005126`  | Refund succeeds initially, then fails              |

**Test Refund Flow**:
1. Create successful payment with test card
2. Initiate refund via Dashboard or API
3. Observe refund status transitions via webhooks

## Integration Testing Checklist

### Frontend Testing

- [ ] Payment form renders correctly with clientSecret
- [ ] Test card validation (Luhn check)
- [ ] Successful payment redirects to order detail page
- [ ] Declined payment shows error message
- [ ] 3DS challenge flow completes
- [ ] Loading states display during processing

### Backend Testing

- [ ] PaymentIntent created with correct amount
- [ ] Metadata includes orderId and userId
- [ ] Webhook receives `payment_intent.succeeded` event
- [ ] Order status updates to "Paid"
- [ ] Webhook receives `payment_intent.payment_failed` event
- [ ] Order status remains "PendingPayment"
- [ ] Idempotency prevents duplicate payments

### OrderService Integration

- [ ] Order created with correct price
- [ ] ClientSecret returned in response (for paid orders)
- [ ] Free orders ($0.00) don't create PaymentIntent
- [ ] Payment failure doesn't break order creation
- [ ] Concurrent order requests handled correctly

## Testing Payment Flows

### Scenario 1: Successful Purchase

```http
### Step 1: Create Order
POST https://localhost:5041/api/orders
Authorization: Bearer {token}
Content-Type: application/json

{
  "leadSheetId": "550e8400-e29b-41d4-a716-446655440000",
  "price": 2.99,
  "currency": "USD",
  "userEmail": "test@example.com",
  "userFullName": "Test User",
  "isAnonymousUser": false
}

### Response:
{
  "orderId": "051cb211-39d1-4c04-98c3-de90401ddc2e",
  "clientSecret": "pi_3Shmfm0KeUOyEA3M1HKGVm79_secret_xxx"
}

### Step 2: Navigate to Payment Page
https://localhost:4200/checkout/payment/051cb211-39d1-4c04-98c3-de90401ddc2e?clientSecret=pi_3Shmfm0KeUOyEA3M1HKGVm79_secret_xxx

### Step 3: Enter Test Card
Card: 4242424242424242
Expiry: 12/34
CVC: 123

### Step 4: Submit Payment
- Payment succeeds
- Redirected to order detail page
- Webhook updates order status to "Paid"
```

### Scenario 2: Declined Payment

```http
### Step 1: Create Order (same as above)

### Step 2: Enter Declined Card
Card: 4000000000000002
Expiry: 12/34
CVC: 123

### Step 3: Submit Payment
- Payment declined
- Error message: "Your card was declined"
- User remains on payment page
- Order status remains "PendingPayment"
- User can retry with different card
```

### Scenario 3: 3D Secure Authentication

```http
### Step 1: Create Order (same as above)

### Step 2: Enter 3DS Card
Card: 4000002500003155
Expiry: 12/34
CVC: 123

### Step 3: Submit Payment
- Redirected to 3DS challenge
- In test mode, auto-completes authentication
- Returned to return_url
- Payment succeeds after authentication
- Order status updated to "Paid"
```

## Testing with .http Files

Create `PaymentService.Api/PaymentService.http` for API testing:

```http
@baseUrl = https://localhost:5041/api
@token = Bearer eyJhbGc...

### Create Payment (via Gateway)
POST {{baseUrl}}/payments
Authorization: {{token}}
Content-Type: application/json

{
  "orderId": "{{$guid}}",
  "userId": "{{$guid}}",
  "provider": "Stripe",
  "amountInCents": 299,
  "currency": "USD",
  "description": "Test payment for order",
  "metadata": {
    "test": "true"
  }
}

### Get Payment Status
GET {{baseUrl}}/payments/{{paymentId}}
Authorization: {{token}}

### Refund Payment
POST {{baseUrl}}/payments/{{paymentId}}/refund
Authorization: {{token}}
Content-Type: application/json

{
  "reason": "requested_by_customer"
}
```

## Webhook Testing

### Quick Start: Docker-Based Setup (Recommended)

**One-command local webhook testing** (no Stripe CLI installation required):

**Windows:**
```powershell
.\src\backend\PaymentService\setup-scripts\stripe\run-stripe-webhook.ps1
```

**Linux/macOS:**
```bash
./src/backend/PaymentService/setup-scripts/stripe/run-stripe-webhook.sh
```

**What this does:**
- Runs Stripe CLI in Docker container (automatic pull)
- Handles Stripe authentication (opens browser on first run)
- Forwards webhooks to local PaymentService
- Displays webhook signing secret for `.env.local`
- Streams real-time webhook logs

**After first run:**
1. Copy the displayed `whsec_xxx` secret
2. Add to root `.env.local`: `STRIPE_WEBHOOK_SECRET=whsec_xxxxxxxxxxxxx`
3. Restart PaymentService

**Complete documentation**: [`../../src/backend/PaymentService/docs/stripe-webhook-local-setup.md`](../../src/backend/PaymentService/docs/stripe-webhook-local-setup.md)

### Trigger Test Events

```powershell
# Windows
.\src\backend\PaymentService\setup-scripts\stripe\trigger-webhook-event.ps1 -Event payment_intent.succeeded

# Linux/macOS
./src/backend/PaymentService/setup-scripts/stripe/trigger-webhook-event.sh --event payment_intent.succeeded
```

**Supported events:**
- `payment_intent.succeeded` - Payment completed
- `payment_intent.payment_failed` - Payment declined
- `charge.refunded` - Refund processed
- `payment_intent.canceled` - Payment canceled

### Validate Integration

Run comprehensive validation:

```powershell
.\src\backend\PaymentService\setup-scripts\stripe\validate-webhook-integration.ps1
```

Checks:
- Docker and Stripe CLI container status
- PaymentService availability
- Webhook signing secret configuration
- RabbitMQ and PostgreSQL connectivity
- End-to-end event flow

### Manual Setup (Alternative)

If you prefer installing Stripe CLI globally:

```powershell
# 1. Install Stripe CLI
scoop install stripe

# 2. Login to Stripe
stripe login

# 3. Forward webhooks to local PaymentService
stripe listen --forward-to https://localhost:5141/api/webhooks/stripe

# 4. Copy webhook signing secret to .env.local
# Output: whsec_xxxxxxxxxxxxx
# Add to .env.local: STRIPE_WEBHOOK_SECRET=whsec_xxxxxxxxxxxxx

# 5. Trigger test webhook events
stripe trigger payment_intent.succeeded
stripe trigger payment_intent.payment_failed
stripe trigger charge.refunded
```

### Verify Webhook Handling

1. Check logs in PaymentService for webhook received
2. Verify event processed correctly
3. Check order status updated in OrderService
4. Verify no duplicate processing (idempotency)

## Common Issues & Solutions

### Issue: "clientSecret is null"

**Cause**: Backend not returning clientSecret (camelCase issue)  
**Solution**: Verify OrderService has `AddJsonOptions` with camelCase serialization

### Issue: Payment form not rendering

**Cause**: Stripe Elements mounting before DOM ready  
**Solution**: Set `isLoading = false` before mounting Elements

### Issue: 3DS redirect not working

**Cause**: Invalid `return_url`  
**Solution**: Ensure `return_url` is absolute URL (e.g., `http://localhost:4200/orders/{orderId}`)

### Issue: Webhook signature verification fails

**Cause**: Wrong webhook secret or missing secret  
**Solution**: Use webhook secret from Stripe CLI or Dashboard webhook settings

### Issue: Duplicate payments created

**Cause**: Missing idempotency key  
**Solution**: PaymentService checks for existing payment by `orderId` before creating new PaymentIntent

## Advanced Testing Scenarios

### Test Payment with Custom Amount

```typescript
// Frontend - Custom price
const orderRequest = {
  leadSheetId: 'xxx',
  price: 99.99,  // Test large amount
  currency: 'USD',
  userEmail: 'test@example.com',
  userFullName: 'Test User',
  isAnonymousUser: false
};
```

### Test Concurrent Payment Attempts

```powershell
# Send multiple payment requests simultaneously
1..5 | ForEach-Object -Parallel {
  Invoke-RestMethod -Uri "https://localhost:5041/api/orders" `
    -Method POST `
    -Headers @{ "Authorization" = "Bearer $token" } `
    -ContentType "application/json" `
    -Body $jsonBody
}
```

Expected: Only one PaymentIntent created per order

### Test Payment Cancellation

```http
### Cancel Payment Before Completion
POST https://localhost:5041/api/payments/{{paymentIntentId}}/cancel
Authorization: {{token}}
```

## Test Data Cleanup

### Reset Test Data

```powershell
# 1. Clear test orders from database
docker exec leadsheet-db psql -U postgres -d leadsheet_orders -c "DELETE FROM order_events WHERE aggregate_id IN (SELECT id FROM order_read_models WHERE status = 'PendingPayment');"

# 2. Clear test payments from Stripe Dashboard
# Navigate to: https://dashboard.stripe.com/test/payments
# Filter by status and bulk delete

# 3. Restart services to clear in-memory state
.\devops\scripts\run-services-local.ps1 payment order gateway
```

## Resources

- **Stripe Testing Docs**: https://docs.stripe.com/testing
- **Stripe API Reference**: https://docs.stripe.com/api
- **Stripe Dashboard (Test Mode)**: https://dashboard.stripe.com/test/dashboard
- **Stripe CLI Docs**: https://docs.stripe.com/cli

## Quick Reference Card Numbers

**For quick copy-paste during testing:**

```
SUCCESS: 4242424242424242 | 12/34 | 123
DECLINE: 4000000000000002 | 12/34 | 123
3D SECURE: 4000002500003155 | 12/34 | 123
INSUFFICIENT FUNDS: 4000000000009995 | 12/34 | 123
```

---

**Last Updated**: December 24, 2025  
**Version**: 1.0  
**Related Docs**: 
- [PaymentService Documentation](./ServiceDocumentation.md)
- [OrderService Integration](../OrderService/ServiceDocumentation.md)
- [Architecture Overview](../../architecture/ArchitectureOverview.md)
