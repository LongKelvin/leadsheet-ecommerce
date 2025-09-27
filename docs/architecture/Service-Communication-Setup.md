# LeadSheetEcommerce - Service Communication Setup

This document describes the implementation of flexible service-to-service communication for the LeadSheetEcommerce microservices architecture.

## 🎯 Overview

The service communication infrastructure enables seamless communication between microservices across different environments:
- **Development**: Services running locally on different ports
- **Docker**: Services running in Docker containers
- **Production**: Services running in Kubernetes clusters

## 🏗️ Architecture Components

### 1. Service URI Provider

**Interface**: `IServiceUriProvider`
```csharp
public interface IServiceUriProvider
{
    string GetServiceUri(string serviceName);
}
```

**Implementation**: `EnvironmentBasedServiceUriProvider`
- Reads service endpoints from `appsettings.{Environment}.json`
- Automatically resolves correct URIs based on current environment
- Throws descriptive errors for missing configurations

### 2. Service Communication Extensions

**Extension Method**: `AddServiceCommunication()`
- Registers `IServiceUriProvider` 
- Configures `HttpClientFactory` for all known services
- Sets up proper timeouts and error handling

### 3. Environment-Specific Configurations

Each service has environment-specific `appsettings` files:

**appsettings.Development.json**
```json
{
  "ServiceUrls": {
    "UserService": "http://localhost:6001",
    "PaymentService": "http://localhost:6002", 
    "OrderService": "http://localhost:6003",
    "LeadService": "http://localhost:6004",
    "FileStorageService": "http://localhost:5240"
  }
}
```

**appsettings.Docker.json**
```json
{
  "ServiceUrls": {
    "UserService": "http://user-service",
    "PaymentService": "http://payment-service",
    "OrderService": "http://order-service", 
    "LeadService": "http://lead-service",
    "FileStorageService": "http://filestorage-service"
  }
}
```

## 🚀 Usage

### 1. Service Registration (Program.cs)

```csharp
// Add service communication infrastructure
builder.Services.AddServiceCommunication();

// Register your service clients
builder.Services.AddScoped<UserServiceClient>();
```

### 2. Service Client Implementation

```csharp
public class UserServiceClient
{
    private readonly HttpClient _httpClient;

    public UserServiceClient(IHttpClientFactory httpClientFactory)
    {
        _httpClient = httpClientFactory.CreateClient("UserService");
    }

    public async Task<string?> GetUserInfoAsync(Guid userId)
    {
        var response = await _httpClient.GetAsync($"/api/users/{userId}");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }
}
```

### 3. Using Service Clients

```csharp
[ApiController]
public class FilesController : ControllerBase
{
    private readonly UserServiceClient _userService;

    public FilesController(UserServiceClient userService)
    {
        _userService = userService;
    }

    [HttpPost("upload")]
    public async Task<IActionResult> Upload(UploadRequest request)
    {
        // Validate user exists before processing file
        var userExists = await _userService.ValidateUserExistsAsync(request.UserId);
        if (!userExists)
            return BadRequest("Invalid user");
            
        // Process file upload...
    }
}
```

## 🐳 Docker Development Workflow

### Infrastructure Setup

Start shared infrastructure (databases, message queues, etc.):
```bash
# Linux/Mac
./devops/scripts/dev-setup.sh infra

# Windows
devops\scripts\dev-setup.bat infra
```

### Service Development Patterns

**Pattern 1: Active Development on FileStorageService**
```bash
# Start dependencies in Docker
./dev-setup.sh services "user payment"

# Run FileStorageService locally via IDE
# - Environment: Development
# - ServiceUrls point to localhost:6001, localhost:6002
```

**Pattern 2: Testing Full System**
```bash
# Start all services in Docker
./dev-setup.sh services "user payment order lead filestorage gateway"
```

**Pattern 3: Gateway + Local Services**
```bash
# Start gateway in Docker, services locally
./dev-setup.sh services "gateway"
# Run other services locally via IDE
```

## 📁 File Structure

```
devops/
├── docker-compose.infrastructure.yml  # Shared infrastructure
├── docker-compose.services.yml        # Application services with profiles
└── scripts/
    ├── dev-setup.sh                   # Linux/Mac development script
    └── dev-setup.bat                  # Windows development script

src/backend/Shared/Shared.Infrastructure/
├── Services/
│   ├── IServiceUriProvider.cs
│   └── EnvironmentBasedServiceUriProvider.cs
└── Extensions/
    └── ServiceCommunicationExtensions.cs

src/backend/[ServiceName]/[ServiceName].Api/
├── appsettings.Development.json       # Local development URLs
├── appsettings.Docker.json           # Docker container URLs
└── Services/
    └── [Other]ServiceClient.cs       # Typed HTTP clients
```

## 🔧 Configuration Examples

### Local Development (Mix of local + Docker)
- **FileStorageService**: Running locally (port 5240)
- **UserService**: Running in Docker (localhost:6001)  
- **PaymentService**: Running in Docker (localhost:6002)

FileStorageService `appsettings.Development.json`:
```json
{
  "ServiceUrls": {
    "UserService": "http://localhost:6001",      // Docker port mapping
    "PaymentService": "http://localhost:6002"    // Docker port mapping
  }
}
```

### Full Docker Environment
All services running in Docker containers:

All services `appsettings.Docker.json`:
```json
{
  "ServiceUrls": {
    "UserService": "http://user-service",        // Docker service name
    "PaymentService": "http://payment-service"   // Docker service name
  }
}
```

## 🛠️ Development Commands

```bash
# Start infrastructure only
./dev-setup.sh infra

# Start specific services (excluding the one you're developing locally)
./dev-setup.sh services "user payment"

# Check running containers
./dev-setup.sh status

# View logs
./dev-setup.sh logs user-service

# Stop everything
./dev-setup.sh stop-services
./dev-setup.sh stop-infra

# Complete cleanup
./dev-setup.sh cleanup
```

## ✅ Benefits

1. **Flexible Development**: Run any combination of services locally or in Docker
2. **Environment Consistency**: Same code works across Development/Docker/Production
3. **Easy Testing**: Switch between environments without code changes
4. **Type Safety**: Strongly-typed service clients with proper error handling
5. **Performance**: Proper HttpClient pooling and timeout management
6. **Debugging**: Easy to debug individual services while dependencies run in Docker

## 🔍 Troubleshooting

**Service Not Found Errors**
- Check `ServiceUrls` configuration in appropriate `appsettings.{Environment}.json`
- Verify service names match Docker container names
- Ensure Docker services are running (`./dev-setup.sh status`)

**Connection Refused**
- Check if target service is running
- Verify port mappings in docker-compose files
- Check firewall settings for local development

**Timeout Issues**
- Adjust timeout settings in `ServiceCommunicationExtensions.cs`
- Check service health and performance
- Monitor logs for slow operations
