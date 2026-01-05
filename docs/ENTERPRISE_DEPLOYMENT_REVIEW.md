# Enterprise Deployment Review: LeadSheet E-Commerce Platform

> **Document Status**: Technical Review and Remediation Plan  
> **Date**: December 28, 2025  
> **Scope**: Cloud-readiness assessment for Azure deployment

---

## Executive Summary

This document provides a comprehensive review of enterprise deployment readiness for the LeadSheet E-Commerce platform. The review identified several architectural patterns that work well for local development but require modification for enterprise-grade cloud deployment.

### Key Findings Summary

| Area | Status | Priority | Effort |
|------|--------|----------|--------|
| Service Discovery Abstraction | Partial | P0 | Medium |
| Hardcoded Port References | Violation | P0 | High |
| Frontend Environment Config | Violation | P1 | Medium |
| CORS Configuration | Violation | P1 | Low |
| Ocelot Gateway Config | Good | - | - |
| Docker Compose Services | Good | - | - |

---

## 1. Current State Analysis

### 1.1 What Works Well

#### Service URI Provider Pattern (Correct Foundation)

The codebase implements a proper abstraction layer for service discovery:

```
Shared.Infrastructure/
  Services/
    IServiceUriProvider.cs          -- Interface abstraction
    EnvironmentBasedServiceUriProvider.cs  -- Environment-aware implementation
  Constants/
    ServiceNames.cs                 -- Logical service names
  Extensions/
    ServiceCommunicationExtensions.cs  -- HttpClient factory registration
```

**Priority Resolution Order:**
1. Environment Variables (highest)
2. `appsettings.json` ServiceUrls section
3. Default development fallback (lowest)

**Positive Pattern Example:**
```csharp
// Correct: Uses logical service name
client.BaseAddress = new Uri(uriProvider.GetServiceUri(ServiceNames.OrderService));
```

#### Docker Compose Configuration (Correct Pattern)

Services communicate via DNS-based names in Docker:
```yaml
environment:
  - USERSERVICE_SERVICE_URL=http://userservice
  - ORDERSERVICE_SERVICE_URL=http://orderservice
  - PAYMENTSERVICE_SERVICE_URL=http://paymentservice
```

#### Ocelot Gateway (Environment Variable Support)

Gateway configuration uses environment variable placeholders:
```json
{
  "DownstreamHostAndPorts": [{
    "Host": "${USER_SERVICE_HOST}",
    "Port": "${USER_SERVICE_PORT}"
  }]
}
```

---

### 1.2 Critical Issues Identified

#### Issue 1: Hardcoded Localhost Fallback in ServiceUriProvider

**Location**: [EnvironmentBasedServiceUriProvider.cs](../../src/backend/Shared/Shared.Infrastructure/Services/EnvironmentBasedServiceUriProvider.cs)

**Problem**: Default fallback includes hardcoded localhost URLs with ports.

```csharp
// VIOLATION: Hardcoded ports in production code
private static string? GetDefaultDevelopmentUri(string serviceName)
{
    return serviceName switch
    {
        ServiceNames.ApiGateway => $"http://localhost:{ServicePorts.ApiGateway}",
        ServiceNames.UserService => $"http://localhost:{ServicePorts.UserService}",
        // ...
    };
}
```

**Risk**: If environment variables are not set, system falls back to localhost which:
- Will fail silently in cloud environments
- Creates security vulnerability if partially configured
- Makes debugging deployment issues difficult

**Severity**: P0 - Critical

---

#### Issue 2: Frontend Hardcoded Service URLs

**Location**: Multiple files in `src/frontend/LeadSheetFrontend/src/app/api/`

**Files Affected**:

| File | Hardcoded URL | Issue |
|------|---------------|-------|
| `user-client.ts` | `https://localhost:5001` | Direct service access |
| `reference-data-client.ts` | `http://localhost:5085` | Direct service access |
| `order-client.ts` | `http://localhost:5094` | Direct service access |
| `leadsheet-client.ts` | `http://localhost:5085` | Direct service access |
| `auth-client.ts` | `https://localhost:5001` | Direct service access |
| `public-leadsheet-client.ts` | `http://localhost:5085` | Direct service access |
| `auth-debug.component.ts` | `http://localhost:5041/api/users/${userId}` | Inline URL in code |

**Example Violation**:
```typescript
// VIOLATION: Hardcoded URL in API client
this.baseUrl = baseUrl ?? 'https://localhost:5001';
```

**Risk**:
- Frontend calls services directly instead of through gateway
- Port assumptions break in any non-local environment
- Security: Exposes internal service topology to client

**Severity**: P0 - Critical

---

#### Issue 3: Hardcoded CORS Origins

**Location**: Multiple Program.cs files

**Affected Services**:
- [UserService/Program.cs](../../src/backend/UserService/UserService.Api/Program.cs)
- [OrderService/Program.cs](../../src/backend/OrderService/OrderService.Api/Program.cs)
- [ApiGateway/Program.cs](../../src/backend/ApiGateway/Program.cs)

**Example**:
```csharp
// VIOLATION: Hardcoded origins
policyBuilder.WithOrigins("http://localhost:4200")
```

```csharp
// VIOLATION: Multiple hardcoded origins
policy.WithOrigins(
    "http://localhost:4200",   // Frontend dev server
    "https://localhost:4200",  // Frontend HTTPS
    "http://localhost:5041",   // API Gateway
    "https://localhost:5041"   // API Gateway HTTPS
)
```

**Risk**: CORS blocks legitimate requests from production frontend domains.

**Severity**: P1 - High

---

#### Issue 4: Backend Configuration Files with Localhost URLs

**Location**: `appsettings.Development.json` files

**Example from UserService**:
```json
{
  "ServiceUrls": {
    "ApiGateway": "http://localhost:5041",
    "UserService": "http://localhost:5134",
    "PaymentService": "http://localhost:5085",
    "OrderService": "http://localhost:5141"
  }
}
```

**Risk**: Acceptable for Development.json, but patterns may be copied incorrectly.

**Severity**: P2 - Medium (acceptable for dev, needs audit for prod)

---

#### Issue 5: JWT Authority Hardcoded

**Location**: Multiple services

**Example**:
```csharp
// OrderService/Program.cs
var authority = authOptions?.Authority ?? "https://localhost:5001";
```

**Risk**: Authentication fails if UserService authority not configured.

**Severity**: P1 - High

---

## 2. Azure Services Required

### 2.1 Recommended Azure Architecture

```
                                    Internet
                                        |
                            +---------------------+
                            |   Azure Front Door  |
                            |   (CDN + WAF)       |
                            +---------------------+
                                        |
                    +-------------------+-------------------+
                    |                                       |
            +-------v-------+                   +-----------v-----------+
            | Azure Static  |                   |  Azure API Management |
            | Web Apps      |                   |  (API Gateway)        |
            | (Angular SPA) |                   +-----------+-----------+
            +---------------+                               |
                                            +---------------+---------------+
                                            |               |               |
                                    +-------v--+    +-------v--+    +-------v--+
                                    |Container |    |Container |    |Container |
                                    |Apps:     |    |Apps:     |    |Apps:     |
                                    |UserSvc   |    |OrderSvc  |    |PaymentSvc|
                                    +----+-----+    +----+-----+    +----+-----+
                                         |              |               |
                        +----------------+------+-------+-------+-------+
                        |                       |               |
                +-------v-------+    +----------v---------+   +-v---------+
                | Azure Database|    | Azure Service Bus  |   | Azure     |
                | for PostgreSQL|    | (RabbitMQ Replace) |   | Redis     |
                +---------------+    +--------------------+   +-----------+
                                                |
                                    +-----------v-----------+
                                    |  Azure Blob Storage   |
                                    |  (MinIO Replacement)  |
                                    +-----------------------+
```

### 2.2 Azure Services List

| Service | Purpose | Current Local Equivalent | SKU Recommendation |
|---------|---------|--------------------------|-------------------|
| **Azure Container Apps** | Microservices hosting | Docker containers | Consumption (start) |
| **Azure API Management** | API Gateway | Ocelot | Developer/Basic |
| **Azure Database for PostgreSQL** | Primary database | PostgreSQL 15 | Flexible Server |
| **Azure Cache for Redis** | Distributed caching | Redis 7.2 | Basic C0 (start) |
| **Azure Service Bus** | Message broker | RabbitMQ | Standard |
| **Azure Blob Storage** | File storage | MinIO | Standard_LRS |
| **Azure Key Vault** | Secrets management | Environment variables | Standard |
| **Azure Front Door** | CDN + WAF | N/A | Standard |
| **Azure Static Web Apps** | Angular SPA hosting | `ng serve` | Standard |
| **Azure Monitor** | Observability | Prometheus/Grafana | Pay-as-you-go |
| **Application Insights** | APM | N/A | Pay-as-you-go |

### 2.3 Azure Container Apps Configuration

```yaml
# Example Container Apps environment configuration
properties:
  appName: user-service
  configuration:
    ingress:
      external: false  # Internal only
      targetPort: 80
      transport: auto
    secrets:
      - name: db-connection-string
        keyVaultUrl: https://leadsheet-kv.vault.azure.net/secrets/userdb-conn
    registries:
      - server: leadsheetacr.azurecr.io
        identity: system
  template:
    containers:
      - name: user-service
        image: leadsheetacr.azurecr.io/userservice:latest
        env:
          - name: USERSERVICE_SERVICE_URL
            value: http://user-service  # DNS-based discovery
          - name: ORDERSERVICE_SERVICE_URL
            value: http://order-service
```

### 2.4 Service Discovery in Azure Container Apps

Azure Container Apps provides **built-in DNS-based service discovery**:

```
# Internal service DNS format
http://<app-name>.<environment-name>.internal
# Or simply
http://<app-name>  (within same environment)
```

**Configuration Required**:
```
USERSERVICE_SERVICE_URL=http://user-service
ORDERSERVICE_SERVICE_URL=http://order-service
PAYMENTSERVICE_SERVICE_URL=http://payment-service
```

No ports needed. Azure handles routing internally.

---

## 3. Cost Estimation (Azure)

### 3.1 Staging Environment (Development/Testing)

| Service | Configuration | Est. Monthly Cost |
|---------|--------------|------------------|
| Container Apps | 6 services, 0.25 vCPU, 0.5 GB each | ~$50-100 |
| PostgreSQL Flexible | Burstable B1ms | ~$15 |
| Redis Cache | Basic C0 | ~$16 |
| Service Bus | Standard | ~$10 |
| Blob Storage | 100 GB | ~$2 |
| API Management | Developer | ~$50 |
| Key Vault | Standard | ~$5 |
| **Total Staging** | | **~$150-200/month** |

### 3.2 Production Environment

| Service | Configuration | Est. Monthly Cost |
|---------|--------------|------------------|
| Container Apps | 6 services, 1 vCPU, 2 GB each, 2 replicas | ~$300-500 |
| PostgreSQL Flexible | General Purpose D2s v3 | ~$100 |
| Redis Cache | Standard C1 | ~$80 |
| Service Bus | Standard (high throughput) | ~$50 |
| Blob Storage | 1 TB + egress | ~$30 |
| API Management | Standard | ~$150 |
| Front Door | Standard | ~$35 |
| Static Web Apps | Standard | ~$9 |
| Key Vault | Standard | ~$10 |
| Application Insights | 10 GB/month | ~$25 |
| **Total Production** | | **~$800-1000/month** |

---

## 4. Remediation Action Plan

### Phase 1: Critical Fixes (Week 1-2)

#### Task 1.1: Remove Hardcoded Fallback URLs
**Priority**: P0  
**Effort**: 4 hours  
**Owner**: Backend Team

Modify `EnvironmentBasedServiceUriProvider.cs`:
- Remove `GetDefaultDevelopmentUri()` fallback
- Throw explicit exception if service URL not configured
- Add startup validation for required service URLs

#### Task 1.2: Fix Frontend API Clients
**Priority**: P0  
**Effort**: 8 hours  
**Owner**: Frontend Team

- All API clients must use `environment.gatewayUrl` as base
- Remove all hardcoded localhost references
- Create `environment.prod.ts` with production gateway URL
- Remove direct service port references

#### Task 1.3: Create Production Environment Files
**Priority**: P0  
**Effort**: 4 hours

- Create `appsettings.Production.json` for each service
- Use environment variable placeholders only
- No default values for service URLs

### Phase 2: Configuration Hardening (Week 2-3)

#### Task 2.1: CORS Configuration Update
**Priority**: P1  
**Effort**: 4 hours

- Move allowed origins to configuration
- Support environment-specific origins
- Document required origins per environment

#### Task 2.2: JWT Authority Configuration
**Priority**: P1  
**Effort**: 2 hours

- Remove hardcoded fallback authority
- Add startup validation for JWT configuration
- Document required auth settings

#### Task 2.3: Ocelot Production Configuration
**Priority**: P1  
**Effort**: 4 hours

- Create `Ocelot.Production.json`
- Remove all port references
- Use service names only

### Phase 3: Azure Infrastructure (Week 3-4)

#### Task 3.1: Create Azure Infrastructure
**Priority**: P1  
**Effort**: 16 hours

- Terraform/Bicep scripts for infrastructure
- Container Apps environment setup
- Networking configuration (VNet, private endpoints)

#### Task 3.2: CI/CD Pipeline
**Priority**: P1  
**Effort**: 12 hours

- GitHub Actions / Azure DevOps pipelines
- Container image build and push
- Environment-specific deployments

#### Task 3.3: Secret Management
**Priority**: P1  
**Effort**: 4 hours

- Azure Key Vault integration
- Service identity configuration
- Secret rotation procedures

### Phase 4: Observability & Security (Week 4-5)

#### Task 4.1: Application Insights Integration
**Priority**: P2  
**Effort**: 8 hours

- Add Application Insights SDK to all services
- Configure distributed tracing
- Set up alerts and dashboards

#### Task 4.2: Security Hardening
**Priority**: P2  
**Effort**: 8 hours

- Enable managed identities
- Configure private endpoints
- Review and restrict network access

---

## 5. Technical Specifications

### 5.1 Required Environment Variables (Production)

```bash
# Core Service URLs (DNS-based, no ports)
APIGATEWAY_SERVICE_URL=http://api-gateway
USERSERVICE_SERVICE_URL=http://user-service
PAYMENTSERVICE_SERVICE_URL=http://payment-service
ORDERSERVICE_SERVICE_URL=http://order-service
LEADSERVICE_SERVICE_URL=http://lead-service
FILESTORAGESERVICE_SERVICE_URL=http://file-storage-service

# Database
DATABASE_CONNECTION_STRING=<from-keyvault>

# Redis
REDIS_CONNECTION_STRING=<azure-redis-host>:6380,password=<key>,ssl=True

# Service Bus (replaces RabbitMQ)
SERVICEBUS_CONNECTION_STRING=<from-keyvault>

# Blob Storage (replaces MinIO)
AZURE_STORAGE_CONNECTION_STRING=<from-keyvault>
AZURE_STORAGE_CONTAINER=leadsheet-files

# Auth
JWT_AUTHORITY=https://user-service
JWT_AUDIENCE=leadsheet-api

# CORS
ALLOWED_ORIGINS=https://app.leadsheet.com,https://admin.leadsheet.com

# Application Insights
APPLICATIONINSIGHTS_CONNECTION_STRING=<instrumentation-key>
```

### 5.2 Service Communication Diagram (Target State)

```
Frontend (SPA)                    Angular Static Web App
      |
      | HTTPS (api.leadsheet.com)
      v
Azure API Management              Public endpoint, auth, rate limiting
      |
      | HTTP (internal DNS)
      v
+-----+-----+-----+-----+-----+
|     |     |     |     |     |
v     v     v     v     v     v
User  Lead  Order Payment File  Notification
Svc   Svc   Svc   Svc    Svc   Svc
      |     |     |      |
      +--+--+--+--+------+
         |
         v
    Service Bus (events)
```

---

## 6. Risk Assessment

### 6.1 Migration Risks

| Risk | Likelihood | Impact | Mitigation |
|------|------------|--------|------------|
| Service discovery misconfiguration | Medium | High | Extensive testing in staging |
| Database migration issues | Medium | High | Use Azure DMS, test restoration |
| Message broker compatibility | Low | Medium | Abstract messaging layer |
| Storage migration | Low | Low | Use AzCopy for data transfer |
| DNS propagation delays | Low | Low | Use Azure Traffic Manager |

### 6.2 Rollback Strategy

1. Maintain parallel environments during migration
2. DNS-based traffic switching (instant rollback)
3. Database point-in-time restore capability
4. Container image versioning for service rollback

---

## 7. Success Criteria

### 7.1 Deployment Readiness Checklist

- [ ] No hardcoded URLs in production code
- [ ] All service communication via logical names
- [ ] Environment-specific configuration files
- [ ] CORS origins configurable per environment
- [ ] JWT authority configurable
- [ ] Health checks passing for all services
- [ ] Distributed tracing operational
- [ ] Secrets in Key Vault
- [ ] CI/CD pipelines functional
- [ ] Staging environment validated

### 7.2 Performance Criteria

| Metric | Target |
|--------|--------|
| API Gateway latency | < 50ms added |
| Service-to-service latency | < 10ms |
| Database query p95 | < 100ms |
| Message delivery | < 1s |
| Error rate | < 0.1% |

---

## Appendix A: File-by-File Remediation List

### Backend Files Requiring Changes

| File | Change Required |
|------|-----------------|
| `EnvironmentBasedServiceUriProvider.cs` | Remove localhost fallback |
| `UserService/Program.cs` | CORS from config |
| `OrderService/Program.cs` | CORS from config, JWT from config |
| `ApiGateway/Program.cs` | CORS from config |
| `PaymentService/Program.cs` | JWT from config |
| All `appsettings.Development.json` | Audit ServiceUrls section |

### Frontend Files Requiring Changes

| File | Change Required |
|------|-----------------|
| `user-client.ts` | Use environment.gatewayUrl |
| `reference-data-client.ts` | Use environment.gatewayUrl |
| `order-client.ts` | Use environment.gatewayUrl |
| `leadsheet-client.ts` | Use environment.gatewayUrl |
| `auth-client.ts` | Use environment.gatewayUrl |
| `public-leadsheet-client.ts` | Use environment.gatewayUrl |
| `auth-debug.component.ts` | Remove inline URL |
| `environment.ts` | Verify gateway-only access |
| `environment.development.ts` | Verify gateway-only access |

---

## Appendix B: Azure CLI Commands Reference

```bash
# Create resource group
az group create --name rg-leadsheet-prod --location eastus

# Create Container Apps environment
az containerapp env create \
  --name leadsheet-env \
  --resource-group rg-leadsheet-prod \
  --location eastus

# Create PostgreSQL server
az postgres flexible-server create \
  --resource-group rg-leadsheet-prod \
  --name leadsheet-db \
  --admin-user leadsheet_admin \
  --admin-password <secure-password> \
  --sku-name Standard_D2s_v3

# Create Redis cache
az redis create \
  --resource-group rg-leadsheet-prod \
  --name leadsheet-cache \
  --sku Basic \
  --vm-size c0

# Create Service Bus namespace
az servicebus namespace create \
  --resource-group rg-leadsheet-prod \
  --name leadsheet-bus \
  --sku Standard

# Create Storage account
az storage account create \
  --resource-group rg-leadsheet-prod \
  --name leadsheetfiles \
  --sku Standard_LRS

# Create Key Vault
az keyvault create \
  --resource-group rg-leadsheet-prod \
  --name leadsheet-kv
```

---

## Document Control

| Version | Date | Author | Changes |
|---------|------|--------|---------|
| 1.0 | 2025-12-28 | System Review | Initial document |

