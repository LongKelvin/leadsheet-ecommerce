# ApiGateway Service Documentation

## ServiceOverview

ApiGateway is the central entry point for all client requests in the LeadSheet E-commerce platform. Built on Ocelot, it handles request routing, JWT authentication, rate limiting, and CORS policies.

**Technology Stack:**
- ASP.NET Core 9.0
- Ocelot 23.3.3 (API Gateway)
- Serilog (Structured Logging)
- OpenIddict (JWT Validation)

**Running Environment:**
- Development: `https://localhost:5041`
- Docker: `http://apigateway:8000`

## ResponsibilitiesAndBoundaries

### Core Responsibilities
- Route incoming HTTP requests to appropriate downstream microservices
- Validate JWT tokens issued by UserService
- Enforce rate limiting per endpoint
- Apply CORS policies for frontend access
- Provide health check endpoint
- Extract and forward user claims to downstream services

### Boundary Rules
- Does NOT implement business logic
- Does NOT store data
- Does NOT transform request/response payloads
- Only performs authentication validation, NOT authorization (delegated to services)

## Architecture

### Configuration System

The gateway uses environment-aware configuration with variable resolution:

```csharp
// Environment Detection
bool isDockerEnvironment = 
    Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true" ||
    Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Docker";

// Configuration File Selection
string ocelotConfigFile = isDockerEnvironment 
    ? "Ocelot.Docker.json" 
    : (environment == "Development" ? "Ocelot.Development.json" : "Ocelot.json");
```

Environment variables in configuration files use `${VAR_NAME}` syntax and are resolved at runtime with fallback values for development.

### Authentication Flow

```
1. Client Request → ApiGateway (Authorization: Bearer <token>)
2. Extract JWT from header/query/cookie
3. Validate token against UserService authority (https://userservice:5001)
4. Extract claims (sub, email, role)
5. Forward request with claims to downstream service
6. Return response to client
```

**JWT Validation Parameters:**
- `ValidateIssuerSigningKey`: true
- `ValidateIssuer`: true
- `ValidateAudience`: false (OpenIddict doesn't include aud claim by default)
- `ValidateLifetime`: true
- `ValidIssuer`: `https://${USER_SERVICE_HOST}:${USER_SERVICE_PORT}`
- `ClockSkew`: 5 minutes

**Important:** `RequireHttpsMetadata` is set to `false` for development due to self-signed certificates. This MUST be `true` in production.

## ApiEndpoints

### Gateway Endpoint

| Method | Path | Description |
|--------|------|-------------|
| GET | `/health` | Health check endpoint returning service status |

Response:
```json
{
  "Status": "Healthy",
  "Service": "ApiGateway",
  "Timestamp": "2024-12-20T10:30:00Z"
}
```

## RoutingConfiguration

### Route Patterns

All routes follow the pattern:
```
UpstreamPath: /api/{service}/{resource}/{action}
DownstreamPath: /api/{resource}/{action}
DownstreamHost: ${SERVICE_HOST}:${SERVICE_PORT}
```

### Implemented Routes

#### UserService Routes

| Upstream Path | Downstream | Scheme | Auth Required | Rate Limit |
|---------------|-----------|--------|---------------|------------|
| `/connect/{everything}` | `/connect/{everything}` | HTTPS | No | 20 req/min |
| `/api/auth/{everything}` | `/api/auth/{everything}` | HTTPS | No | 10 req/min |
| `/api/users/{everything}` | `/api/users/{everything}` | HTTPS | Yes | 100 req/min |

**Forwarded Headers:**
- `X-Forwarded-Host`: Original host
- `X-Forwarded-Proto`: Original scheme

#### FileStorageService Routes

| Upstream Path | Downstream | Scheme | Auth Required | Rate Limit |
|---------------|-----------|--------|---------------|------------|
| `/api/files/{everything}` | `/api/files/{everything}` | HTTP | Yes | 50 req/min |

**Forwarded Headers:**
- `Authorization`: Bearer token
- `X-User-Id`: From `sub` claim
- `X-User-Email`: From `email` claim
- `X-User-Name`: From `name` claim
- `X-User-Roles`: From `role` claim

#### LeadService Routes

| Upstream Path | Downstream | Scheme | Auth Required | Rate Limit |
|---------------|-----------|--------|---------------|------------|
| `/api/public/leadsheets/{everything}` | `/api/public/leadsheets/{everything}` | HTTP | No | 200 req/min |
| `/api/leadsheets/{everything}` | `/api/leadsheets/{everything}` | HTTP | Yes | 100 req/min |
| `/api/Genres/{everything}` | `/api/Genres/{everything}` | HTTP | Yes | 100 req/min |
| `/api/MusicalKeys/{everything}` | `/api/MusicalKeys/{everything}` | HTTP | Yes | 100 req/min |
| `/api/Musicians/{everything}` | `/api/Musicians/{everything}` | HTTP | Yes | 100 req/min |
| `/api/Currencies/{everything}` | `/api/Currencies/{everything}` | HTTP | Yes | 100 req/min |

**Forwarded Headers:**
- `Authorization`: Bearer token
- `X-Forwarded-Host`: Original host
- `X-Forwarded-Proto`: Original scheme

#### OrderService Routes

| Upstream Path | Downstream | Scheme | Auth Required | Rate Limit |
|---------------|-----------|--------|---------------|------------|
| `/api/Orders/{everything}` | `/api/Orders/{everything}` | HTTP | Yes | 50 req/min |

**Forwarded Headers:**
- `Authorization`: Bearer token
- `X-User-Id`: From `sub` claim
- `X-User-Email`: From `email` claim

#### PaymentService Routes

| Upstream Path | Downstream | Scheme | Auth Required | Rate Limit |
|---------------|-----------|--------|---------------|------------|
| `/api/payments/{everything}` | `/api/payments/{everything}` | HTTP | Yes | 30 req/min |

**Forwarded Headers:**
- `X-Forwarded-Host`: Original host
- `X-Forwarded-Proto`: Original scheme

## AuthenticationAndAuthorization

### JWT Bearer Authentication

Configured via `AddJwtBearer` with:

```csharp
options.Authority = $"https://{userServiceHost}:{userServiceHttpsPort}";
options.RequireHttpsMetadata = false; // Development only
options.SaveToken = true;
```

### Token Extraction

The gateway attempts multiple methods to extract tokens:

1. Authorization header: `Authorization: Bearer <token>`
2. Query parameter: `?access_token=<token>`
3. Context token (set by previous middleware)

### Event Handlers

```csharp
OnMessageReceived    → Extract token from multiple sources
OnTokenValidated     → Log successful validation and claims
OnAuthenticationFailed → Log failure but don't block (pass to downstream)
OnChallenge          → Log challenge but don't block
```

**Critical Behavior:** Authentication failures do NOT block requests. They are logged and passed to downstream services, which perform their own authorization checks.

## CORS Configuration

Policy Name: `AllowFrontend`

**Allowed Origins:**
- `http://localhost:4200` (Development)
- `https://app.leadsheet.com` (Production)

**Allowed Methods:** Any
**Allowed Headers:** Any
**Credentials:** Allowed

**Development Override:** `SetIsOriginAllowed(origin => true)` allows any origin during development.

## RateLimiting

### Global Configuration

```json
{
  "QuotaExceededMessage": "Rate limit exceeded. Please try again later.",
  "HttpStatusCode": 429,
  "ClientIdHeader": "ClientId"
}
```

### Rate Limit Rules

Rate limits are defined per route:
- **Period**: `1m` (1 minute)
- **PeriodTimespan**: 60 seconds
- **Limit**: Varies by endpoint (10-200 requests per minute)

**Whitelist:** Empty (no clients exempted)

## ConfigurationAndEnvironmentVariables

### Required Environment Variables

| Variable | Development Default | Docker Default | Purpose |
|----------|-------------------|----------------|---------|
| `USER_SERVICE_HOST` | localhost | userservice | UserService hostname |
| `USER_SERVICE_PORT` | 5001 | 5000 | UserService HTTPS port |
| `FILE_STORAGE_HOST` | localhost | filestorage | FileStorageService hostname |
| `FILE_STORAGE_PORT` | 5240 | 5004 | FileStorageService port |
| `LEAD_SERVICE_HOST` | localhost | leadservice | LeadService hostname |
| `LEAD_SERVICE_PORT` | 5085 | 5001 | LeadService port |
| `ORDER_SERVICE_HOST` | localhost | orderservice | OrderService hostname |
| `ORDER_SERVICE_PORT` | 5094 | 5003 | OrderService port |
| `PAYMENT_SERVICE_HOST` | localhost | paymentservice | PaymentService hostname |
| `PAYMENT_SERVICE_PORT` | 5141 | 5002 | PaymentService port |
| `API_GATEWAY_URL` | http://localhost:5041 | http://apigateway:8000 | Gateway base URL |

### Configuration Files

- `Ocelot.Development.json`: Local development with localhost services
- `Ocelot.Docker.json`: Docker Compose with container networking
- `Ocelot.json`: Production configuration
- `appsettings.json`: Logging and base settings

### Logging Configuration

Uses Serilog with:
- Console output (JSON formatter)
- File output: `C:\ProjectLogs\ApiGateway\apigateway-.log` (daily rolling)
- Enrichers: `FromLogContext`, `WithThreadId`, `WithEnvironmentName`

## ErrorHandlingAndValidation

### Error Scenarios

| Scenario | Behavior | HTTP Status |
|----------|----------|-------------|
| Invalid route | Ocelot returns error | 404 |
| Rate limit exceeded | Ocelot blocks request | 429 |
| JWT validation failure | Log and pass through | Varies by downstream |
| Service unavailable | Ocelot connection error | 503 |
| Invalid JWT format | Log and pass through | Varies by downstream |

### Logging Levels

- **Information:** Token extraction, validation success, route resolution
- **Warning:** Authentication failures, missing tokens, challenge events
- **Error:** Configuration loading errors, middleware exceptions

## KnownLimitations

1. **SSL Certificate Validation Disabled in Development**: `RequireHttpsMetadata = false` allows self-signed certificates. This compromises security and MUST be enabled for production.

2. **Authentication Pass-Through**: Failed JWT validation does not block requests. Downstream services must re-validate.

3. **No Circuit Breaker**: If downstream services fail, the gateway does not implement retry or fallback logic.

4. **No Request Transformation**: The gateway passes requests unchanged. Services must handle all data transformation.

5. **Global CORS in Development**: `SetIsOriginAllowed(origin => true)` allows any origin during development, which is a security risk if deployed.

6. **Temporary Configuration Files**: The gateway creates temporary files for resolved environment variables, which may fail to delete on Windows due to file locking.

7. **No Response Caching**: All requests are forwarded to downstream services without caching.

8. **Fixed Rate Limits**: Rate limits are configured per endpoint and cannot be adjusted at runtime without redeployment.
