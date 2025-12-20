# Development Environment Guide

This project supports three different development environments:

## Pure Local Development

**Use Case**: Everything running locally on your machine (no Docker)  
**Configuration File**: `.env.local`  
**Best for**: Offline development, minimal resource usage

### Configuration:
- **Database**: Local PostgreSQL installation (manual setup required)
- **Services**: All running with `dotnet run` directly
- **Infrastructure**: Local installations of Redis, RabbitMQ, MinIO
- **URLs**: All localhost connections with development ports

### Setup:
```powershell
# Install infrastructure locally (Windows examples):
# - PostgreSQL 15: Download from postgresql.org
# - Redis: Download from redis.io or use WSL
# - RabbitMQ: Download from rabbitmq.com
# - MinIO: Download from min.io

# Create databases manually:
psql -U postgres
CREATE DATABASE "UsersDB";
CREATE DATABASE "FileStorageDB";
CREATE DATABASE "LeadDB";
CREATE DATABASE "PaymentDB";
CREATE DATABASE "OrderDB";

# Run services with development ports:
cd src\backend\UserService\UserService.Api
dotnet run --urls "https://localhost:5134"

cd src\backend\FileStorageService\FileStorageService.Api
dotnet run --urls "http://localhost:5240"
```

### Development Ports (launchSettings.json):
- **ApiGateway**: http://localhost:5041
- **UserService**: https://localhost:5134 (HTTPS required for OpenIddict)
- **FileStorageService**: http://localhost:5240
- **LeadService**: http://localhost:5094
- **PaymentService**: http://localhost:5085
- **OrderService**: http://localhost:5141

---

## Hybrid Development (Recommended for Debugging)

**Use Case**: Infrastructure in Docker + Application services running locally  
**Configuration File**: `.env.local`  
**Best for**: Debugging, development, rapid iteration

### Why This is the Best Approach:
✅ **Easy Debugging**: Set breakpoints, step through code in IDE (Visual Studio/Rider)  
✅ **Fast Restarts**: Changes take effect immediately without Docker rebuild  
✅ **Hot Reload**: File changes automatically detected  
✅ **Real Infrastructure**: PostgreSQL, Redis, RabbitMQ, MinIO properly configured  
✅ **Service Discovery**: Automatic environment detection via `IServiceUriProvider`

### Setup:
```powershell
# Terminal 1: Start infrastructure services in Docker
.\devops\scripts\start-infrastructure.ps1

# Wait for health checks to pass (PostgreSQL, Redis, RabbitMQ, MinIO)

# Terminal 2: Start UserService locally for debugging
cd src\backend\UserService\UserService.Api
dotnet run --urls "https://localhost:5134"

# Terminal 3: Start FileStorageService locally for debugging
cd src\backend\FileStorageService\FileStorageService.Api
dotnet run --urls "http://localhost:5240"

# Terminal 4: (Optional) Start ApiGateway locally
cd src\backend\ApiGateway
dotnet run --urls "http://localhost:5041"
```

### Service Communication (Hybrid Mode):
- **UserService** ↔ **FileStorageService**: `http://localhost:5240` (via IServiceUriProvider)
- **Services** ↔ **PostgreSQL**: `localhost:5432` (6 logical databases)
- **Services** ↔ **Redis**: `localhost:6379` (cache and sessions)
- **Services** ↔ **RabbitMQ**: `localhost:5672` (AMQP), `localhost:15672` (management UI)
- **Services** ↔ **MinIO**: `localhost:9000` (API), `localhost:9001` (console)

### How Environment Detection Works:
```csharp
// Automatic detection in IServiceUriProvider
var isDockerEnvironment = 
    Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true" ||
    Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Docker";

// Returns appropriate URL:
// Docker: http://userservice:5000
// Local/Hybrid: http://localhost:5134
```

---

## Full Docker Deployment

**Use Case**: Production-like testing, CI/CD pipelines  
**Configuration File**: `.env.docker`  
**Best for**: Integration testing, deployment validation

### Configuration:
- **All services**: Running in Docker containers with Docker networking
- **Communication**: Docker internal DNS (service names as hostnames)
- **Access**: Via API Gateway (http://localhost:8000)
- **Profiles**: Docker Compose profiles for selective service startup

### Setup:
```powershell
# Start all services in Docker
.\devops\scripts\start-docker.ps1

# Or use Docker Compose directly with profiles:
cd devops
docker-compose --profile all up -d

# Start only specific services:
docker-compose --profile gateway --profile user --profile filestorage up -d
```

### Docker Service URLs (Internal):
- **ApiGateway**: http://apigateway:80 (external: http://localhost:8000)
- **UserService**: http://userservice:80 (external via gateway)
- **FileStorageService**: http://filestorageservice:80 (external via gateway)
- **LeadService**: http://leadservice:80
- **PaymentService**: http://paymentservice:80
- **OrderService**: http://orderservice:80
- **PostgreSQL**: postgresql://leadsheet-db:5432
- **RabbitMQ**: amqp://rabbitmq:5672
- **MinIO**: http://minio:9000
- **Redis**: redis://redis:6379

### Docker Compose Profiles:
- `infrastructure`: PostgreSQL, Redis, RabbitMQ, MinIO, pgAdmin
- `gateway`: ApiGateway service
- `user`: UserService
- `filestorage`: FileStorageService
- `lead`: LeadService
- `payment`: PaymentService
- `order`: OrderService
- `all`: All services including infrastructure

---

## Comparison Table

| Aspect | Pure Local | **Hybrid (Recommended)** | Full Docker |
|--------|------------|---------------------------|-------------|
| **Debugging** | ✅ Easy (IDE) | ✅ Easy (IDE) | ❌ Complex (logs only) |
| **Setup Complexity** | ❌ High (manual infra) | ✅ Medium (Docker infra) | ✅ Low (Docker all) |
| **Infrastructure** | Manual install | 🐳 Docker | 🐳 Docker |
| **Service Restart** | ✅ Instant | ✅ Instant | ❌ Slow rebuild |
| **Hot Reload** | ✅ Yes | ✅ Yes | ❌ No |
| **Production-like** | ❌ No | ✅ Partially | ✅ Yes |
| **Resource Usage** | Low | Medium | High |
| **Best for** | Offline dev | **Development & Debug** | Testing & CI/CD |

### Key Differences:

**Pure Local**:
- Requires manual installation of PostgreSQL, Redis, RabbitMQ, MinIO
- Lowest resource usage but highest setup complexity
- Good for offline development without Docker

**Hybrid (Recommended)**:
- Infrastructure in Docker (one-command start)
- Application services run locally (full debugging capability)
- Best balance of convenience and debugging power
- Automatic environment detection via `IServiceUriProvider`

**Full Docker**:
- Everything containerized (most production-like)
- Requires Docker rebuild for code changes
- Best for integration testing and CI/CD pipelines
- Uses Docker Compose profiles for selective service startup

---

## Quick Start Commands

### For Hybrid Development (Recommended):
```powershell
# Terminal 1: Start infrastructure
.\devops\scripts\start-infrastructure.ps1

# Terminal 2: Start UserService locally
cd src/backend/UserService/UserService.Api
dotnet run --urls "http://localhost:5000"

# Terminal 3: Start FileStorageService locally
cd src/backend/FileStorageService/FileStorageService.Api
dotnet run --urls "http://localhost:5100"
```

### For Full Docker:
```powershell
.\devops\scripts\start-docker.ps1
```

### To Stop Everything:
```powershell
.\devops\scripts\stop-services.ps1
```

---

## Service URLs by Environment

### Hybrid Development (Recommended):

**Application Services** (running locally):
- **ApiGateway**: http://localhost:5041
- **UserService**: https://localhost:5134 (HTTPS for OpenIddict OAuth2)
- **FileStorageService**: http://localhost:5240
- **LeadService**: http://localhost:5094
- **PaymentService**: http://localhost:5085
- **OrderService**: http://localhost:5141

**Infrastructure Services** (Docker):
- **PostgreSQL**: localhost:5432
  - Databases: UsersDB, FileStorageDB, LeadDB, PaymentDB, OrderDB
- **pgAdmin**: http://localhost:5050 (admin@leadsheet.com / admin@123)
- **RabbitMQ Management**: http://localhost:15672 (admin / admin@123)
- **MinIO Console**: http://localhost:9001 (admin / admin@123)
- **MinIO API**: http://localhost:9000
- **Redis**: localhost:6379

### Full Docker:

**External Access** (via API Gateway):
- **API Gateway**: http://localhost:8000
- **All Service APIs**: Routed through gateway
  - Example: http://localhost:8000/api/users/
  - Example: http://localhost:8000/api/files/

**Infrastructure** (same as Hybrid):
- **PostgreSQL**: localhost:5432
- **pgAdmin**: http://localhost:5050
- **RabbitMQ Management**: http://localhost:15672
- **MinIO Console**: http://localhost:9001
- **Redis**: localhost:6379

**Docker Internal URLs** (for service-to-service communication):
- Services use Docker DNS: `http://userservice`, `http://filestorageservice`, etc.
- IServiceUriProvider automatically resolves correct URLs based on environment

---

## Environment Detection

The system automatically detects the runtime environment and adjusts service URLs accordingly.

### Detection Mechanism:

```csharp
// From Shared.Infrastructure.Services.ServiceUriProvider
public string GetServiceUri(string serviceName) {
    var isDockerEnvironment = 
        Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true" ||
        Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Docker";
    
    if (isDockerEnvironment) {
        // Docker: Use service names (Docker DNS)
        return $"http://{serviceName.ToLower()}";
    } else {
        // Local/Hybrid: Use localhost with specific ports
        var port = ServicePorts.Development[serviceName];
        return $"http://localhost:{port}";
    }
}
```

### Environment Indicators:

1. **Docker Container**: `DOTNET_RUNNING_IN_CONTAINER=true`
   - Set automatically by Docker
   - Services use Docker DNS (service names)
   
2. **Docker Compose**: `ASPNETCORE_ENVIRONMENT=Docker`
   - Set in docker-compose.yaml
   - Enables Docker-specific configuration
   
3. **Hybrid/Local**: Neither above set
   - Services use localhost with development ports
   - Infrastructure accessed via localhost

### Configuration Pattern (Double-Indirection):

```json
// appsettings.json (stores KEYS)
{
  "Database": {
    "ConnectionString": "DATABASE_CONNECTION_STRING"
  }
}
```

```bash
# .env.local or .env.docker (provides VALUES)
DATABASE_CONNECTION_STRING=Host=localhost;Port=5432;Database=UsersDB;...
```

No manual configuration needed - the system adapts automatically!
