# Enterprise Deployment Remediation Tracking

> **Document Purpose**: Track implementation of enterprise deployment fixes  
> **Created**: December 28, 2025  
> **Status**: Active

---

## Implementation Status Dashboard

| Phase | Task | Status | Assigned | Target |
|-------|------|--------|----------|--------|
| 1 | Remove Hardcoded Fallback URLs | NOT_STARTED | - | Week 1 |
| 1 | Fix Frontend API Clients | NOT_STARTED | - | Week 1 |
| 1 | Create Production Environment Files | NOT_STARTED | - | Week 1 |
| 2 | CORS Configuration Update | NOT_STARTED | - | Week 2 |
| 2 | JWT Authority Configuration | NOT_STARTED | - | Week 2 |
| 2 | Ocelot Production Configuration | NOT_STARTED | - | Week 2 |
| 3 | Create Azure Infrastructure | NOT_STARTED | - | Week 3 |
| 3 | CI/CD Pipeline | NOT_STARTED | - | Week 3 |
| 3 | Secret Management | NOT_STARTED | - | Week 3 |
| 4 | Application Insights Integration | NOT_STARTED | - | Week 4 |
| 4 | Security Hardening | NOT_STARTED | - | Week 4 |

---

## Phase 1: Critical Fixes

### Task 1.1: Remove Hardcoded Fallback URLs

**File**: `src/backend/Shared/Shared.Infrastructure/Services/EnvironmentBasedServiceUriProvider.cs`

**Current Code (Problematic)**:
```csharp
private static string? GetDefaultDevelopmentUri(string serviceName)
{
    return serviceName switch
    {
        ServiceNames.ApiGateway => $"http://localhost:{ServicePorts.ApiGateway}",
        ServiceNames.UserService => $"http://localhost:{ServicePorts.UserService}",
        ServiceNames.PaymentService => $"http://localhost:{ServicePorts.PaymentService}",
        ServiceNames.OrderService => $"http://localhost:{ServicePorts.OrderService}",
        ServiceNames.LeadService => $"http://localhost:{ServicePorts.LeadService}",
        ServiceNames.FileStorageService => $"http://localhost:{ServicePorts.FileStorageService}",
        _ => null
    };
}
```

**Required Changes**:

1. Make fallback conditional on environment:
```csharp
private string? GetDefaultDevelopmentUri(string serviceName)
{
    // Only allow fallback in Development environment
    var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
    if (environment != "Development")
    {
        return null; // Force explicit configuration in non-dev environments
    }
    
    return serviceName switch
    {
        ServiceNames.ApiGateway => $"http://localhost:{ServicePorts.ApiGateway}",
        // ... rest of switch
    };
}
```

2. Add startup validation extension:
```csharp
public static class ServiceUriValidationExtensions
{
    public static void ValidateServiceUrls(this IServiceProvider services)
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        if (environment == "Development") return;
        
        var uriProvider = services.GetRequiredService<IServiceUriProvider>();
        var requiredServices = new[] 
        {
            ServiceNames.UserService,
            ServiceNames.OrderService,
            ServiceNames.PaymentService,
            ServiceNames.LeadService,
            ServiceNames.FileStorageService
        };
        
        var missing = new List<string>();
        foreach (var service in requiredServices)
        {
            try { uriProvider.GetServiceUri(service); }
            catch { missing.Add(service); }
        }
        
        if (missing.Any())
        {
            throw new InvalidOperationException(
                $"Missing service URL configuration for: {string.Join(", ", missing)}. " +
                "Ensure environment variables are set for production deployment.");
        }
    }
}
```

**Acceptance Criteria**:
- [ ] Development environment continues to work with localhost fallback
- [ ] Production/Staging throws exception if service URLs not configured
- [ ] All services include validation on startup
- [ ] Unit tests cover both scenarios

---

### Task 1.2: Fix Frontend API Clients

**Files to Update**:

#### 1. `src/frontend/LeadSheetFrontend/src/app/api/user-client.ts`

**Current**:
```typescript
this.baseUrl = baseUrl ?? 'https://localhost:5001';
```

**Required**:
```typescript
// Inject environment in constructor or use provider
import { environment } from '../../environments/environment';

this.baseUrl = baseUrl ?? environment.gatewayUrl;
```

#### 2. `src/frontend/LeadSheetFrontend/src/app/api/reference-data-client.ts`

**Current** (multiple occurrences):
```typescript
this.baseUrl = baseUrl ?? "http://localhost:5085";
```

**Required**:
```typescript
import { environment } from '../../environments/environment';
this.baseUrl = baseUrl ?? environment.gatewayUrl;
```

#### 3. `src/frontend/LeadSheetFrontend/src/app/api/order-client.ts`

**Current**:
```typescript
this.baseUrl = baseUrl ?? "http://localhost:5094";
```

**Required**:
```typescript
import { environment } from '../../environments/environment';
this.baseUrl = baseUrl ?? environment.gatewayUrl;
```

#### 4. `src/frontend/LeadSheetFrontend/src/app/api/leadsheet-client.ts`

**Current** (multiple occurrences):
```typescript
this.baseUrl = baseUrl ?? "http://localhost:5085";
```

**Required**:
```typescript
import { environment } from '../../environments/environment';
this.baseUrl = baseUrl ?? environment.gatewayUrl;
```

#### 5. `src/frontend/LeadSheetFrontend/src/app/api/auth-client.ts`

**Current**:
```typescript
this.baseUrl = baseUrl ?? "https://localhost:5001";
```

**Required**:
```typescript
import { environment } from '../../environments/environment';
this.baseUrl = baseUrl ?? environment.gatewayUrl;
```

#### 6. `src/frontend/LeadSheetFrontend/src/app/api/public-leadsheet-client.ts`

**Current**:
```typescript
this.baseUrl = baseUrl ?? "http://localhost:5085";
```

**Required**:
```typescript
import { environment } from '../../environments/environment';
this.baseUrl = baseUrl ?? environment.gatewayUrl;
```

#### 7. `src/frontend/LeadSheetFrontend/src/app/features/user/components/auth-debug/auth-debug.component.ts`

**Current**:
```typescript
fetch(`http://localhost:5041/api/users/${userId}`, {
```

**Required**:
```typescript
import { environment } from '../../../../../environments/environment';
// ...
fetch(`${environment.gatewayUrl}/api/users/${userId}`, {
```

**Acceptance Criteria**:
- [ ] All API clients use `environment.gatewayUrl`
- [ ] No `localhost` references in client code
- [ ] Frontend works correctly in all environments
- [ ] E2E tests pass

---

### Task 1.3: Create Production Environment Files

#### File: `src/backend/UserService/UserService.Api/appsettings.Production.json`

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Warning",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "Database": {
    "ConnectionString": "${DATABASE_CONNECTION_STRING}"
  },
  "Redis": {
    "ConnectionString": "${REDIS_CONNECTION_STRING}"
  },
  "RabbitMQ": {
    "Host": "${RABBITMQ_HOST}",
    "Port": "${RABBITMQ_PORT}",
    "User": "${RABBITMQ_USER}",
    "Pass": "${RABBITMQ_PASS}"
  },
  "Jwt": {
    "Authority": "${JWT_AUTHORITY}",
    "Audience": "${JWT_AUDIENCE}"
  },
  "Cors": {
    "AllowedOrigins": "${ALLOWED_ORIGINS}"
  }
}
```

Create similar files for:
- [ ] `OrderService/appsettings.Production.json`
- [ ] `PaymentService/appsettings.Production.json`
- [ ] `LeadService/appsettings.Production.json`
- [ ] `FileStorageService/appsettings.Production.json`
- [ ] `NotificationService/appsettings.Production.json`
- [ ] `ApiGateway/appsettings.Production.json`

---

## Phase 2: Configuration Hardening

### Task 2.1: CORS Configuration Update

**Current Pattern** (UserService/Program.cs):
```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularApp", policyBuilder =>
    {
        policyBuilder.WithOrigins("http://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});
```

**Required Pattern**:
```csharp
// In appsettings.json
{
  "Cors": {
    "AllowedOrigins": "http://localhost:4200"  // Dev default
  }
}

// In appsettings.Production.json
{
  "Cors": {
    "AllowedOrigins": "https://app.leadsheet.com,https://admin.leadsheet.com"
  }
}

// In Program.cs
var corsOrigins = builder.Configuration["Cors:AllowedOrigins"]?
    .Split(',', StringSplitOptions.RemoveEmptyEntries) 
    ?? new[] { "http://localhost:4200" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins(corsOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});
```

**Services to Update**:
- [ ] UserService
- [ ] OrderService
- [ ] PaymentService
- [ ] LeadService
- [ ] FileStorageService
- [ ] ApiGateway

---

### Task 2.2: JWT Authority Configuration

**Current Pattern** (OrderService/Program.cs):
```csharp
var authority = authOptions?.Authority ?? "https://localhost:5001";
```

**Required Pattern**:
```csharp
var authority = authOptions?.Authority 
    ?? throw new InvalidOperationException(
        "JWT Authority is not configured. Set 'Authentication:Authority' in configuration.");
```

**Services to Update**:
- [ ] OrderService
- [ ] PaymentService
- [ ] LeadService
- [ ] FileStorageService
- [ ] ApiGateway

---

### Task 2.3: Ocelot Production Configuration

**File**: `src/backend/ApiGateway/Ocelot.Production.json`

```json
{
  "Routes": [
    {
      "DownstreamPathTemplate": "/api/auth/{everything}",
      "DownstreamScheme": "http",
      "DownstreamHostAndPorts": [
        {
          "Host": "user-service"
        }
      ],
      "UpstreamPathTemplate": "/api/auth/{everything}",
      "UpstreamHttpMethod": [ "GET", "POST", "PUT", "DELETE" ]
    }
  ],
  "GlobalConfiguration": {
    "BaseUrl": "${API_GATEWAY_URL}"
  }
}
```

**Note**: No ports specified - Azure Container Apps handles routing.

---

## Phase 3: Azure Infrastructure

### Task 3.1: Infrastructure as Code

Create Bicep templates in `devops/azure/`:

```
devops/azure/
  main.bicep                 # Main orchestration
  modules/
    containerApps.bicep      # Container Apps environment + apps
    postgresql.bicep         # Database
    redis.bicep              # Cache
    serviceBus.bicep         # Messaging
    storage.bicep            # Blob storage
    keyVault.bicep           # Secrets
    apim.bicep               # API Management
  parameters/
    dev.parameters.json
    staging.parameters.json
    prod.parameters.json
```

### Task 3.2: CI/CD Pipeline

Create GitHub Actions workflow:

```yaml
# .github/workflows/deploy.yml
name: Deploy to Azure

on:
  push:
    branches: [main, develop]
  workflow_dispatch:
    inputs:
      environment:
        description: 'Environment to deploy'
        required: true
        default: 'staging'
        type: choice
        options:
          - staging
          - production

jobs:
  build:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      
      - name: Build and push container images
        # ... ACR login and docker build/push
        
  deploy:
    needs: build
    runs-on: ubuntu-latest
    environment: ${{ github.event.inputs.environment || 'staging' }}
    steps:
      - name: Deploy to Container Apps
        uses: azure/container-apps-deploy-action@v1
        # ...
```

---

## Phase 4: Observability

### Task 4.1: Application Insights

Add to each service's `.csproj`:
```xml
<PackageReference Include="Microsoft.ApplicationInsights.AspNetCore" Version="2.22.0" />
```

Add to Program.cs:
```csharp
builder.Services.AddApplicationInsightsTelemetry(options =>
{
    options.ConnectionString = builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"];
});
```

---

## Validation Checklist

### Pre-Deployment

- [ ] All hardcoded URLs removed from code
- [ ] Environment variables documented
- [ ] appsettings.Production.json created for all services
- [ ] CORS configured from environment
- [ ] JWT authority configured from environment
- [ ] Health checks passing locally
- [ ] Unit tests passing
- [ ] Integration tests passing

### Post-Deployment (Staging)

- [ ] All services healthy in Container Apps
- [ ] Service-to-service communication working
- [ ] Frontend can access API Gateway
- [ ] Authentication flow working
- [ ] File upload/download working
- [ ] Order creation working
- [ ] Payment processing working
- [ ] Email notifications working
- [ ] Logs visible in Application Insights

### Production Go-Live

- [ ] DNS configured
- [ ] SSL certificates installed
- [ ] WAF rules configured
- [ ] Rate limiting enabled
- [ ] Alerts configured
- [ ] Runbook documented
- [ ] Rollback tested

---

## Notes & Decisions

### Decision Log

| Date | Decision | Rationale |
|------|----------|-----------|
| 2025-12-28 | Use Azure Container Apps over AKS | Lower complexity for initial deployment; can migrate later |
| 2025-12-28 | Replace RabbitMQ with Service Bus | Managed service reduces operational overhead |
| 2025-12-28 | Keep PostgreSQL | Direct migration path with Azure Database for PostgreSQL |

### Open Questions

1. **CDN Strategy**: Should we use Azure CDN or Azure Front Door?
   - **Recommendation**: Azure Front Door (includes WAF)

2. **Multi-region**: Do we need multi-region deployment initially?
   - **Recommendation**: Start single region, design for multi-region

3. **Backup Strategy**: What's the RPO/RTO requirement?
   - **Recommendation**: PostgreSQL automated backups, 7-day retention

---

## References

- [ENTERPRISE_DEPLOYMENT_REVIEW.md](./ENTERPRISE_DEPLOYMENT_REVIEW.md) - Full analysis
- [Azure Container Apps Documentation](https://learn.microsoft.com/en-us/azure/container-apps/)
- [Azure Service Bus vs RabbitMQ Migration](https://learn.microsoft.com/en-us/azure/service-bus-messaging/)

