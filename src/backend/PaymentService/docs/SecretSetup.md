# PaymentService - Secrets Management Guide

## Overview

This document explains how to configure secrets for the PaymentService in different environments following .NET Core security best practices.

**✅ Security Principles Applied:**
- ❌ NO secrets in `appsettings.json` or `appsettings.Development.json`
- ✅ User Secrets for local development (non-container)
- ✅ Environment Variables for Docker Compose and production
- ✅ Secrets never committed to source control

---

## 1. Local Development (dotnet run)

### Prerequisites
- .NET 10.0 SDK installed
- Visual Studio, VS Code, or command line

### Step 1: Navigate to Project Directory
```powershell
cd c:\WorkLoad\PersonalProject\leadsheet-ecommerce\LeadSheetEcommerce\src\backend\PaymentService\PaymentService.Api
```

### Step 2: Initialize User Secrets (Already Done)
The project already has a `UserSecretsId` configured in `PaymentService.Api.csproj`:
```xml
<UserSecretsId>aspnet-PaymentService-B8C4F7E2-9A3D-4F1E-B6D8-5C2A1E9F4B7D</UserSecretsId>
```

### Step 3: Set Required Secrets
Run these commands to configure all required secrets:

```powershell
# Database password
dotnet user-secrets set "Database:Password" "admin@123"

# RabbitMQ password
dotnet user-secrets set "RabbitMQ:Password" "admin@123"

# Stripe Test API Key (get from https://dashboard.stripe.com/test/apikeys)
dotnet user-secrets set "Stripe:ApiKey" "sk_test_YOUR_ACTUAL_TEST_KEY"

# Stripe Webhook Secret (get from https://dashboard.stripe.com/test/webhooks)
dotnet user-secrets set "Stripe:WebhookSecret" "whsec_YOUR_ACTUAL_WEBHOOK_SECRET"

# Authentication Authority (User Service URL)
dotnet user-secrets set "Authentication:Authority" "https://localhost:5001"
```

### Step 4: Verify Secrets
List all configured secrets:
```powershell
dotnet user-secrets list
```

Expected output:
```
Authentication:Authority = https://localhost:5001
Database:Password = admin@123
RabbitMQ:Password = admin@123
Stripe:ApiKey = sk_test_...
Stripe:WebhookSecret = whsec_...
```

### Step 5: Run the Application
```powershell
dotnet run --project PaymentService.Api
```

The application will load configuration in this order:
1. `appsettings.json` (structure only, no secrets)
2. `appsettings.Development.json` (non-sensitive overrides like localhost, debug logging)
3. **User Secrets** (your actual secrets)
4. Environment Variables (if set)

---

## 2. Docker Compose Development

### Prerequisites
- Docker Desktop installed and running
- Infrastructure services running (postgres, rabbitmq, redis, minio)

### Step 1: Create .env File in devops/ Directory
```powershell
cd c:\WorkLoad\PersonalProject\leadsheet-ecommerce\LeadSheetEcommerce\devops
```

Copy the existing `.env.example` from PaymentService:
```powershell
Copy-Item ..\src\backend\PaymentService\.env.example .env
```

### Step 2: Edit .env File
Edit `devops/.env` and replace placeholder values with actual secrets:

```bash
# PostgreSQL Configuration
POSTGRES_HOST=postgres
POSTGRES_PORT=5432
POSTGRES_DB=leadsheet_payments
POSTGRES_USER=postgres
POSTGRES_PASSWORD=admin@123

# RabbitMQ Configuration
RABBITMQ_HOST=rabbitmq
RABBITMQ_PORT=5672
RABBITMQ_USER=guest
RABBITMQ_PASSWORD=admin@123

# Stripe Configuration (Test Mode)
STRIPE_SECRET_KEY=sk_test_YOUR_ACTUAL_TEST_KEY
STRIPE_WEBHOOK_SECRET=whsec_YOUR_ACTUAL_WEBHOOK_SECRET

# Authentication
AUTHENTICATION_AUTHORITY=https://localhost:5001
```

### Step 3: Verify .env is in .gitignore
The `.env` file is already in `.gitignore` to prevent accidental commits:
```
# In .gitignore
.env*
.env
```

### Step 4: Start PaymentService with Docker Compose
```powershell
cd devops
docker-compose -f docker-compose.services.yml --profile payment up -d --build
```

The container will load configuration from:
1. `appsettings.json` (structure only)
2. `appsettings.Docker.json` (if exists)
3. **Environment Variables** from `.env` file (via docker-compose)

### Step 5: View Logs
```powershell
docker-compose -f docker-compose.services.yml logs -f payment-service
```

---

## 3. Staging/Production Environments

### Option A: Kubernetes Secrets
```yaml
apiVersion: v1
kind: Secret
metadata:
  name: paymentservice-secrets
  namespace: leadsheet-production
type: Opaque
stringData:
  Database__Password: "SECURE_PRODUCTION_PASSWORD"
  RabbitMQ__Password: "SECURE_RABBITMQ_PASSWORD"
  Stripe__ApiKey: "sk_live_YOUR_LIVE_KEY"
  Stripe__WebhookSecret: "whsec_PRODUCTION_WEBHOOK_SECRET"
```

Apply secret:
```powershell
kubectl apply -f paymentservice-secrets.yaml
```

Reference in deployment:
```yaml
env:
  - name: Database__Password
    valueFrom:
      secretKeyRef:
        name: paymentservice-secrets
        key: Database__Password
```

### Option B: Azure Key Vault / AWS Secrets Manager
Use cloud provider's secrets management service and inject at runtime.

### Option C: Environment Variables (Simple)
Set environment variables directly in hosting platform (Azure App Service, AWS ECS, etc.):
```
Database__Password=SECURE_PASSWORD
RabbitMQ__Password=SECURE_PASSWORD
Stripe__ApiKey=sk_live_...
Stripe__WebhookSecret=whsec_...
```

---

## 4. Configuration Hierarchy

The application loads configuration in this order (later sources override earlier):

1. **appsettings.json** - Base configuration structure, no secrets
2. **appsettings.{Environment}.json** - Environment-specific overrides (hostnames, ports, logging levels)
3. **User Secrets** - Development only, loaded via `dotnet user-secrets`
4. **Environment Variables** - Always loaded, used in Docker/Production

### ASP.NET Core Environment Variable Mapping
Environment variables use double underscore (`__`) to represent JSON hierarchy:

```bash
Database__Password  →  "Database": { "Password": "value" }
Stripe__ApiKey      →  "Stripe": { "ApiKey": "value" }
RabbitMQ__Host      →  "RabbitMQ": { "Host": "value" }
```

---

## 5. Getting Stripe API Keys

### Test Mode (Development)
1. Go to https://dashboard.stripe.com/test/apikeys
2. Copy the **Secret key** (starts with `sk_test_`)
3. Set as `Stripe:ApiKey` in User Secrets or `.env`

### Webhook Secret
1. Go to https://dashboard.stripe.com/test/webhooks
2. Create a webhook endpoint (e.g., `https://localhost:6002/webhooks/stripe`)
3. Copy the **Signing secret** (starts with `whsec_`)
4. Set as `Stripe:WebhookSecret` in User Secrets or `.env`

### Production Mode
1. Complete Stripe account verification
2. Go to https://dashboard.stripe.com/apikeys (live mode)
3. Use **live keys** (start with `sk_live_`) in production environment variables

---

## 6. Troubleshooting

### Issue: "Database:Password configuration is missing"
**Solution:** Verify User Secrets or Environment Variables are set:
```powershell
# Check User Secrets
dotnet user-secrets list

# Check Environment Variables (PowerShell)
$env:Database__Password

# Check Docker environment
docker exec payment-service printenv | grep Database__Password
```

### Issue: User Secrets not loading
**Solution:** Ensure `UserSecretsId` is in `.csproj` and `ASPNETCORE_ENVIRONMENT=Development`:
```powershell
$env:ASPNETCORE_ENVIRONMENT="Development"
dotnet run
```

### Issue: Stripe authentication fails
**Solution:** Verify API key is correct and matches environment (test vs. live):
```powershell
# Check if key starts with sk_test_ (dev) or sk_live_ (prod)
dotnet user-secrets list | Select-String "Stripe:ApiKey"
```

### Issue: Docker container can't connect to database
**Solution:** Verify `.env` file exists in `devops/` directory and contains correct values:
```powershell
cat devops/.env | Select-String "POSTGRES_PASSWORD"
```

---

## 7. Security Checklist

- [ ] ✅ No secrets in `appsettings.json` or `appsettings.Development.json`
- [ ] ✅ `.env` file is in `.gitignore`
- [ ] ✅ User Secrets configured for local development
- [ ] ✅ `.env.example` is documented and up-to-date
- [ ] ✅ Production secrets stored in secure vault (Azure Key Vault, AWS Secrets Manager, etc.)
- [ ] ✅ Stripe test keys used in development, live keys in production
- [ ] ✅ Database passwords are strong and unique per environment
- [ ] ✅ RabbitMQ credentials are unique per environment
- [ ] ⚠️ Never commit `.env` file to source control
- [ ] ⚠️ Never hardcode secrets in C# code

---

## 8. Quick Reference

### User Secrets Commands
```powershell
# Set a secret
dotnet user-secrets set "Key:SubKey" "value"

# List all secrets
dotnet user-secrets list

# Remove a secret
dotnet user-secrets remove "Key:SubKey"

# Clear all secrets
dotnet user-secrets clear

# Show secrets file location
dotnet user-secrets list --help
```

### Environment Variable Examples
```powershell
# PowerShell
$env:Database__Password = "mypassword"
$env:Stripe__ApiKey = "sk_test_..."

# Bash (Linux/macOS)
export Database__Password="mypassword"
export Stripe__ApiKey="sk_test_..."

# Docker Compose (use .env file instead)
```

---

## 9. Additional Resources

- [.NET User Secrets Documentation](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets)
- [ASP.NET Core Configuration](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/configuration)
- [Stripe API Keys](https://stripe.com/docs/keys)
- [Docker Compose Environment Variables](https://docs.docker.com/compose/environment-variables/)
- [12-Factor App Config](https://12factor.net/config)

---

**Last Updated:** 2025-01-19
**Author:** LeadSheet E-commerce Team
