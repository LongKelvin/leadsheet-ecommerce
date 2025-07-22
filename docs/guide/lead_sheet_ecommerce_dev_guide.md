# LeadSheetEcommerce - Microservice Development Guide

This guide outlines the best practices for local development of the LeadSheetEcommerce microservices, focusing on seamless service-to-service communication and flexible runtime configurations across different environments (Local Debug, Local Docker, Production).

---

## 📆 Project Structure for Development
Example
```
/docker
├── docker-compose.infrastructure.yml
├── docker-compose.services.yml
/src
├── UserService/             (Can run locally for active development)
├── OrderService/            (Can run in Docker or locally as needed)
├── PaymentService/
├── FileStorageService/
```

---

## 📣 Docker Compose Setup for Local Development

We use two separate docker-compose files to manage our infrastructure and application services, promoting modularity and control.

### 1. docker-compose.infrastructure.yml
Example
This file defines all shared infrastructure components necessary for the microservices to operate.

```yaml
services:
  rabbitmq:
    image: rabbitmq:3-management
    ports:
      - "5672:5672"
      - "15672:15672"
    container_name: rabbitmq

  postgres:
    image: postgres:15
    environment:
      POSTGRES_USER: dev
      POSTGRES_PASSWORD: dev
    ports:
      - "5432:5432"
    container_name: postgres

  redis:
    image: redis
    ports:
      - "6379:6379"
    container_name: redis

  minio:
    image: minio/minio
    ports:
      - "9000:9000"
      - "9001:9001" # MinIO Console Port
    environment:
      MINIO_ROOT_USER: minio
      MINIO_ROOT_PASSWORD: password
    command: server /data --console-address ":9001"
    container_name: minio
```

### 2. docker-compose.services.yml (with Profiles)
Example
This file defines our application microservices, utilizing Docker Compose profiles to selectively start services. This is crucial for local development where you might only be actively working on one service while its dependencies run in Docker.

```yaml
services:
  user-service:
    profiles: ["user"]
    build:
      context: ../src/UserService
    ports:
      - "6001:80"
    environment:
      ASPNETCORE_ENVIRONMENT: Docker
    depends_on:
      - rabbitmq
      - postgres
      - redis
      - minio

  payment-service:
    profiles: ["payment"]
    build:
      context: ../src/PaymentService
    ports:
      - "6002:80"
    environment:
      ASPNETCORE_ENVIRONMENT: Docker
    depends_on:
      - rabbitmq
      - postgres
      - redis
      - minio

  order-service:
    profiles: ["order"]
    build:
      context: ../src/OrderService
    ports:
      - "6003:80"
    environment:
      ASPNETCORE_ENVIRONMENT: Docker
    depends_on:
      - rabbitmq
      - postgres
      - redis
      - minio
```

### ➡️ How to Run with Profiles

**Only run infrastructure:**

```bash
docker compose -f docker-compose.infrastructure.yml up -d
```

**Run specific services (e.g., payment & order, excluding user-service):**

```bash
docker compose -f docker-compose.services.yml --profile payment --profile order up --build
```

> The `--build` flag ensures your service images are rebuilt if there are changes in your source code.

---

## 🔄 Multi-environment HttpClient Configuration

To ensure flexible and correct service-to-service communication across different environments, we implement a custom `IServiceUriProvider`.

### `IServiceUriProvider.cs`

```csharp
public interface IServiceUriProvider
{
    string GetServiceUri(string serviceName);
}
```

### `EnvironmentBasedServiceUriProvider.cs`

```csharp
// This should be placed in a shared infrastructure project
public class EnvironmentBasedServiceUriProvider : IServiceUriProvider
{
    private readonly IConfiguration _config;

    public EnvironmentBasedServiceUriProvider(IConfiguration config) => _config = config;

    public string GetServiceUri(string serviceName)
    {
        return _config[$"ServiceUrls:{serviceName}"]
            ?? throw new InvalidOperationException($"Missing configuration for service: {serviceName}");
    }
}
```

### `Program.cs` (Registering Services)

```csharp
builder.Services.AddSingleton<IServiceUriProvider, EnvironmentBasedServiceUriProvider>();

builder.Services.AddHttpClient("UserService", (sp, client) =>
{
    var uriProvider = sp.GetRequiredService<IServiceUriProvider>();
    client.BaseAddress = new Uri(uriProvider.GetServiceUri("UserService"));
});

builder.Services.AddHttpClient("PaymentService", (sp, client) =>
{
    var uriProvider = sp.GetRequiredService<IServiceUriProvider>();
    client.BaseAddress = new Uri(uriProvider.GetServiceUri("PaymentService"));
});

builder.Services.AddHttpClient("OrderService", (sp, client) =>
{
    var uriProvider = sp.GetRequiredService<IServiceUriProvider>();
    client.BaseAddress = new Uri(uriProvider.GetServiceUri("OrderService"));
});
```

---

## 🔧 Environment-specific `appsettings.*.json` Configurations

### `appsettings.Development.json`

```json
{
  "ServiceUrls": {
    "UserService": "http://localhost:6001",
    "PaymentService": "http://localhost:6002",
    "OrderService": "http://localhost:6003"
  }
}
```

### `appsettings.Docker.json`

```json
{
  "ServiceUrls": {
    "UserService": "http://user-service",
    "PaymentService": "http://payment-service",
    "OrderService": "http://order-service"
  }
}
```

### `appsettings.Production.json`

```json
{
  "ServiceUrls": {
    "UserService": "http://user-service.default.svc.cluster.local",
    "PaymentService": "http://payment-service.default.svc.cluster.local",
    "OrderService": "http://order-service.default.svc.cluster.local"
  }
}
```

---

## 🧪 Sample Service Call Using HttpClientFactory

```csharp
public class UserServiceClient
{
    private readonly HttpClient _httpClient;

    public UserServiceClient(IHttpClientFactory factory)
    {
        _httpClient = factory.CreateClient("UserService");
    }

    public async Task<string> GetUserInfoAsync(Guid userId)
    {
        var response = await _httpClient.GetAsync($"/api/users/{userId}");
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }
}
```

---

## 💬 TL;DR - Key Takeaways

- ✅ Use `docker-compose` to separate infrastructure from application services
- ✅ Leverage Docker Compose **profiles** to selectively run services
- ✅ Run only the service you're actively working on locally (e.g., via Visual Studio)
- ✅ Use `IServiceUriProvider` to dynamically resolve service endpoints by environment
- ✅ Use `HttpClientFactory` for safe, scalable HTTP communication

---

## 🚀 Sample Dev Workflow (Working on `PaymentService`)

```bash
# 1. Start infrastructure
$ docker compose -f docker-compose.infrastructure.yml up -d

# 2. Start required dependencies (excluding payment)
$ docker compose -f docker-compose.services.yml --profile user --profile order up --build

# 3. Start PaymentService from Visual Studio or CLI for debugging
```

This setup allows for rapid iteration of one service while maintaining consistent environments for dependencies.

