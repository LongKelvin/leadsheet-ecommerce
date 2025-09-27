# ApiGateway Configuration Guide

Comprehensive configuration guide for the ApiGateway using Ocelot in the LeadSheet E-commerce platform.

## 📋 **Overview**

The ApiGateway serves as the single entry point for all client requests, providing routing, authentication, rate limiting, and cross-cutting concerns using Ocelot framework.

## 🏗️ **Gateway Architecture**

```
┌─────────────────────────────────────────────────────────────┐
│                    Clients                                  │
│  (Web App, Mobile App, Third-party APIs)                   │
└─────────────────┬───────────────────────────────────────────┘
                  │
┌─────────────────▼───────────────────────────────────────────┐
│                 API Gateway                                 │
│              (Ocelot - Port 5041/8000)                     │
├─────────────────────────────────────────────────────────────┤
│  • Authentication & Authorization                          │
│  • Rate Limiting & Throttling                             │
│  • Request/Response Transformation                         │
│  • Load Balancing                                          │
│  • Circuit Breaker                                         │
│  • Logging & Monitoring                                    │
└─────────┬─────┬─────┬─────┬─────┬─────────────────────────┘
          │     │     │     │     │
      ┌───▼─┐ ┌─▼──┐ ┌▼───┐ ┌▼───┐ ┌▼────────┐
      │User │ │Lead│ │Pay │ │Ord │ │FileStore│
      │Svc  │ │Svc │ │Svc │ │Svc │ │   Svc   │
      └─────┘ └────┘ └────┘ └────┘ └─────────┘
```

## 🔧 **Ocelot Configuration**

### **Main Configuration (Ocelot.json)**
```json
{
  "Routes": [
    {
      "DownstreamPathTemplate": "/api/auth/{everything}",
      "DownstreamScheme": "https",
      "DownstreamHostAndPorts": [
        {
          "Host": "localhost",
          "Port": 5134
        }
      ],
      "UpstreamPathTemplate": "/api/auth/{everything}",
      "UpstreamHttpMethod": [ "GET", "POST", "PUT", "DELETE" ],
      "RouteClaimsRequirement": {},
      "AddHeadersToRequest": {},
      "AddClaimsToRequest": {},
      "RouteClaimsRequirement": {},
      "AddQueriesToRequest": {},
      "RequestIdKey": "OcRequestId",
      "FileCacheOptions": { "TtlSeconds": 0 },
      "RateLimitOptions": {
        "ClientWhitelist": [],
        "EnableRateLimiting": true,
        "Period": "1m",
        "PeriodTimespan": 60,
        "Limit": 30
      },
      "AuthenticationOptions": {
        "AuthenticationProviderKey": "",
        "AllowedScopes": []
      },
      "HttpHandlerOptions": {
        "AllowAutoRedirect": false,
        "UseCookieContainer": false,
        "UseTracing": true
      },
      "LoadBalancerOptions": {
        "Type": "LeastConnection"
      }
    },
    {
      "DownstreamPathTemplate": "/api/users/{everything}",
      "DownstreamScheme": "https",
      "DownstreamHostAndPorts": [
        {
          "Host": "localhost",
          "Port": 5134
        }
      ],
      "UpstreamPathTemplate": "/api/users/{everything}",
      "UpstreamHttpMethod": [ "GET", "POST", "PUT", "DELETE", "PATCH" ],
      "AuthenticationOptions": {
        "AuthenticationProviderKey": "Bearer",
        "AllowedScopes": []
      },
      "RateLimitOptions": {
        "EnableRateLimiting": true,
        "Period": "1m",
        "PeriodTimespan": 60,
        "Limit": 60
      }
    },
    {
      "DownstreamPathTemplate": "/api/files/{everything}",
      "DownstreamScheme": "https",
      "DownstreamHostAndPorts": [
        {
          "Host": "localhost",
          "Port": 5240
        }
      ],
      "UpstreamPathTemplate": "/api/files/{everything}",
      "UpstreamHttpMethod": [ "GET", "POST", "PUT", "DELETE" ],
      "AuthenticationOptions": {
        "AuthenticationProviderKey": "Bearer",
        "AllowedScopes": []
      },
      "RateLimitOptions": {
        "EnableRateLimiting": true,
        "Period": "1m",
        "PeriodTimespan": 60,
        "Limit": 10
      },
      "QoSOptions": {
        "ExceptionsAllowedBeforeBreaking": 3,
        "DurationOfBreak": 5000,
        "TimeoutValue": 300000
      }
    },
    {
      "DownstreamPathTemplate": "/api/leadsheets/{everything}",
      "DownstreamScheme": "https",
      "DownstreamHostAndPorts": [
        {
          "Host": "localhost",
          "Port": 5085
        }
      ],
      "UpstreamPathTemplate": "/api/leadsheets/{everything}",
      "UpstreamHttpMethod": [ "GET", "POST", "PUT", "DELETE" ],
      "AuthenticationOptions": {
        "AuthenticationProviderKey": "Bearer",
        "AllowedScopes": []
      },
      "RateLimitOptions": {
        "EnableRateLimiting": true,
        "Period": "1m",
        "PeriodTimespan": 60,
        "Limit": 100
      }
    },
    {
      "DownstreamPathTemplate": "/api/payments/{everything}",
      "DownstreamScheme": "https",
      "DownstreamHostAndPorts": [
        {
          "Host": "localhost",
          "Port": 5141
        }
      ],
      "UpstreamPathTemplate": "/api/payments/{everything}",
      "UpstreamHttpMethod": [ "GET", "POST", "PUT", "DELETE" ],
      "AuthenticationOptions": {
        "AuthenticationProviderKey": "Bearer",
        "AllowedScopes": []
      },
      "RateLimitOptions": {
        "EnableRateLimiting": true,
        "Period": "1m",
        "PeriodTimespan": 60,
        "Limit": 20
      }
    },
    {
      "DownstreamPathTemplate": "/api/orders/{everything}",
      "DownstreamScheme": "https",
      "DownstreamHostAndPorts": [
        {
          "Host": "localhost",
          "Port": 5094
        }
      ],
      "UpstreamPathTemplate": "/api/orders/{everything}",
      "UpstreamHttpMethod": [ "GET", "POST", "PUT", "DELETE" ],
      "AuthenticationOptions": {
        "AuthenticationProviderKey": "Bearer",
        "AllowedScopes": []
      },
      "RateLimitOptions": {
        "EnableRateLimiting": true,
        "Period": "1m",
        "PeriodTimespan": 60,
        "Limit": 30
      }
    }
  ],
  "GlobalConfiguration": {
    "BaseUrl": "https://localhost:5041",
    "ServiceDiscoveryProvider": {
      "Host": "localhost",
      "Port": 8500,
      "Type": "Consul"
    },
    "RateLimitOptions": {
      "DisableRateLimitHeaders": false,
      "QuotaExceededMessage": "Rate limit exceeded. Please try again later.",
      "HttpStatusCode": 429,
      "ClientIdHeader": "ClientId"
    },
    "QoSOptions": {
      "ExceptionsAllowedBeforeBreaking": 3,
      "DurationOfBreak": 5000,
      "TimeoutValue": 5000
    }
  }
}
```

### **Environment-Specific Configuration**

#### **Development (Ocelot.Development.json)**
```json
{
  "Routes": [
    {
      "DownstreamPathTemplate": "/api/auth/{everything}",
      "DownstreamScheme": "https",
      "DownstreamHostAndPorts": [
        {
          "Host": "localhost",
          "Port": 5134
        }
      ],
      "UpstreamPathTemplate": "/api/auth/{everything}",
      "UpstreamHttpMethod": [ "GET", "POST", "PUT", "DELETE" ]
    }
  ],
  "GlobalConfiguration": {
    "BaseUrl": "https://localhost:5041"
  }
}
```

#### **Docker (Ocelot.Docker.json)**
```json
{
  "Routes": [
    {
      "DownstreamPathTemplate": "/api/auth/{everything}",
      "DownstreamScheme": "http",
      "DownstreamHostAndPorts": [
        {
          "Host": "userservice",
          "Port": 5000
        }
      ],
      "UpstreamPathTemplate": "/api/auth/{everything}",
      "UpstreamHttpMethod": [ "GET", "POST", "PUT", "DELETE" ]
    },
    {
      "DownstreamPathTemplate": "/api/files/{everything}",
      "DownstreamScheme": "http",
      "DownstreamHostAndPorts": [
        {
          "Host": "filestorage",
          "Port": 5004
        }
      ],
      "UpstreamPathTemplate": "/api/files/{everything}",
      "UpstreamHttpMethod": [ "GET", "POST", "PUT", "DELETE" ]
    }
  ],
  "GlobalConfiguration": {
    "BaseUrl": "http://apigateway:8000"
  }
}
```

## 🚀 **Program.cs Configuration**

```csharp
// ApiGateway/Program.cs
using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using Ocelot.Provider.Consul;
using Ocelot.Provider.Polly;

var builder = WebApplication.CreateBuilder(args);

// Add configuration
var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";
var isDockerEnvironment = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true";

builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{environment}.json", optional: true, reloadOnChange: true)
    .AddJsonFile("Ocelot.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"Ocelot.{environment}.json", optional: true, reloadOnChange: true);

if (isDockerEnvironment)
{
    builder.Configuration.AddJsonFile("Ocelot.Docker.json", optional: true, reloadOnChange: true);
}

builder.Configuration.AddEnvironmentVariables();

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowSpecificOrigins", policy =>
    {
        policy.WithOrigins("http://localhost:4200", "https://localhost:4200")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

// Add Authentication
builder.Services.AddAuthentication("Bearer")
    .AddJwtBearer("Bearer", options =>
    {
        options.Authority = GetUserServiceAuthority(builder.Configuration);
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateAudience = false,
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Authentication:Issuer"],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
        
        // Development SSL bypass
        if (environment == "Development")
        {
            options.RequireHttpsMetadata = false;
            options.BackchannelHttpHandler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = (sender, cert, chain, sslPolicyErrors) => true
            };
        }
    });

// Add Ocelot
builder.Services.AddOcelot()
    .AddConsul()  // Service discovery
    .AddPolly();  // Circuit breaker and retry policies

// Add Health Checks
builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy())
    .AddUrlGroup(new Uri($"{GetUserServiceAuthority(builder.Configuration)}/health"), "userservice")
    .AddUrlGroup(new Uri($"{GetFileStorageServiceAuthority(builder.Configuration)}/health"), "filestorage");

// Add Logging
builder.Logging.AddConsole();
builder.Logging.AddDebug();

// Add Metrics
builder.Services.AddSingleton<IMetrics>(provider =>
{
    var metricsBuilder = new MetricsBuilder()
        .Configuration.Configure(options =>
        {
            options.DefaultContextLabel = "ApiGateway";
        });
    
    return metricsBuilder.Build();
});

var app = builder.Build();

// Configure pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowSpecificOrigins");

// Add custom middleware
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<MetricsMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

// Use Ocelot
await app.UseOcelot();

app.Run();

// Helper methods
static string GetUserServiceAuthority(IConfiguration configuration)
{
    var isDocker = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true";
    return isDocker 
        ? "http://userservice:5000" 
        : "https://localhost:5134";
}

static string GetFileStorageServiceAuthority(IConfiguration configuration)
{
    var isDocker = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true";
    return isDocker 
        ? "http://filestorage:5004" 
        : "https://localhost:5240";
}
```

## 🔒 **Authentication & Authorization**

### **JWT Authentication Configuration**
```csharp
// Authentication/JwtAuthenticationExtensions.cs
public static class JwtAuthenticationExtensions
{
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var jwtSettings = configuration.GetSection("Authentication");
        var secretKey = configuration[configuration["Authentication:SecretKey"]];
        var issuer = configuration[configuration["Authentication:Issuer"]];
        var audience = configuration[configuration["Authentication:Audience"]];

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
                    ValidateIssuer = true,
                    ValidIssuer = issuer,
                    ValidateAudience = true,
                    ValidAudience = audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero,
                    RequireExpirationTime = true
                };

                options.Events = new JwtBearerEvents
                {
                    OnAuthenticationFailed = context =>
                    {
                        if (context.Exception.GetType() == typeof(SecurityTokenExpiredException))
                        {
                            context.Response.Headers.Add("Token-Expired", "true");
                        }
                        return Task.CompletedTask;
                    },
                    OnTokenValidated = context =>
                    {
                        // Additional token validation logic
                        return Task.CompletedTask;
                    }
                };
            });

        return services;
    }
}
```

### **Custom Authorization Policies**
```csharp
// Authorization/AuthorizationExtensions.cs
public static class AuthorizationExtensions
{
    public static IServiceCollection AddCustomAuthorization(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            // User policies
            options.AddPolicy("UserOnly", policy =>
                policy.RequireAuthenticatedUser()
                      .RequireClaim("role", "user", "admin"));

            // Admin policies
            options.AddPolicy("AdminOnly", policy =>
                policy.RequireAuthenticatedUser()
                      .RequireClaim("role", "admin"));

            // File upload policy
            options.AddPolicy("CanUploadFiles", policy =>
                policy.RequireAuthenticatedUser()
                      .RequireClaim("permission", "file:upload"));

            // Payment policy
            options.AddPolicy("CanMakePayments", policy =>
                policy.RequireAuthenticatedUser()
                      .RequireClaim("permission", "payment:create"));
        });

        return services;
    }
}
```

## 📊 **Middleware Implementation**

### **Request Logging Middleware**
```csharp
// Middleware/RequestLoggingMiddleware.cs
public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        
        // Log request
        _logger.LogInformation("Incoming request: {Method} {Path} from {RemoteIpAddress}",
            context.Request.Method,
            context.Request.Path,
            context.Connection.RemoteIpAddress);

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            
            // Log response
            _logger.LogInformation("Request completed: {Method} {Path} responded {StatusCode} in {ElapsedMilliseconds}ms",
                context.Request.Method,
                context.Request.Path,
                context.Response.StatusCode,
                stopwatch.ElapsedMilliseconds);
        }
    }
}
```

### **Rate Limiting Middleware**
```csharp
// Middleware/RateLimitingMiddleware.cs
public class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IRateLimitProcessor _processor;
    private readonly ILogger<RateLimitingMiddleware> _logger;

    public async Task InvokeAsync(HttpContext context)
    {
        var identity = GetClientIdentity(context);
        var rules = await GetRateLimitRules(context);
        
        foreach (var rule in rules)
        {
            var result = await _processor.ProcessRequestAsync(identity, rule);
            
            if (result.Allowed)
            {
                // Add rate limit headers
                context.Response.Headers.Add("X-RateLimit-Limit", rule.Limit.ToString());
                context.Response.Headers.Add("X-RateLimit-Remaining", result.RemainingRequests.ToString());
                context.Response.Headers.Add("X-RateLimit-Reset", result.ResetTime.ToString());
            }
            else
            {
                // Rate limit exceeded
                context.Response.StatusCode = 429;
                context.Response.Headers.Add("Retry-After", result.RetryAfter.ToString());
                
                await context.Response.WriteAsync("Rate limit exceeded. Please try again later.");
                
                _logger.LogWarning("Rate limit exceeded for client {ClientId} on endpoint {Endpoint}",
                    identity.ClientId, context.Request.Path);
                
                return;
            }
        }

        await _next(context);
    }
}
```

### **Circuit Breaker Configuration**
```csharp
// Middleware/CircuitBreakerExtensions.cs
public static class CircuitBreakerExtensions
{
    public static IServiceCollection AddCircuitBreaker(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<ICircuitBreakerPolicy>(provider =>
        {
            return Policy
                .Handle<HttpRequestException>()
                .Or<TaskCanceledException>()
                .CircuitBreakerAsync(
                    handledEventsAllowedBeforeBreaking: 3,
                    durationOfBreak: TimeSpan.FromSeconds(30),
                    onBreak: (exception, duration) =>
                    {
                        var logger = provider.GetService<ILogger<CircuitBreakerExtensions>>();
                        logger?.LogWarning("Circuit breaker opened for {Duration}s due to: {Exception}",
                            duration.TotalSeconds, exception.Message);
                    },
                    onReset: () =>
                    {
                        var logger = provider.GetService<ILogger<CircuitBreakerExtensions>>();
                        logger?.LogInformation("Circuit breaker reset");
                    });
        });

        return services;
    }
}
```

## 🔄 **Load Balancing**

### **Service Discovery with Consul**
```csharp
// ServiceDiscovery/ConsulServiceDiscovery.cs
public class ConsulServiceDiscovery : IServiceDiscovery
{
    private readonly IConsulClient _consulClient;
    private readonly ILogger<ConsulServiceDiscovery> _logger;

    public async Task<List<ServiceEndpoint>> GetServicesAsync(string serviceName)
    {
        try
        {
            var services = await _consulClient.Health.Service(serviceName, string.Empty, true);
            
            return services.Response.Select(service => new ServiceEndpoint
            {
                Host = service.Service.Address,
                Port = service.Service.Port,
                Health = service.Checks.All(check => check.Status == HealthStatus.Passing)
            }).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to discover services for {ServiceName}", serviceName);
            return new List<ServiceEndpoint>();
        }
    }
}
```

### **Custom Load Balancer**
```csharp
// LoadBalancing/CustomLoadBalancer.cs
public class CustomLoadBalancer : ILoadBalancer
{
    private readonly IServiceDiscovery _serviceDiscovery;
    private readonly ILogger<CustomLoadBalancer> _logger;
    private readonly ConcurrentDictionary<string, int> _roundRobinCounters = new();

    public async Task<ServiceEndpoint> ChooseAsync(string serviceName, HttpContext context)
    {
        var services = await _serviceDiscovery.GetServicesAsync(serviceName);
        var healthyServices = services.Where(s => s.Health).ToList();

        if (!healthyServices.Any())
        {
            _logger.LogWarning("No healthy services found for {ServiceName}", serviceName);
            throw new ServiceUnavailableException($"No healthy instances of {serviceName} available");
        }

        // Round-robin load balancing
        var counter = _roundRobinCounters.AddOrUpdate(serviceName, 0, (key, value) => (value + 1) % healthyServices.Count);
        var selectedService = healthyServices[counter];

        _logger.LogDebug("Selected service {Host}:{Port} for {ServiceName}",
            selectedService.Host, selectedService.Port, serviceName);

        return selectedService;
    }
}
```

## 📈 **Monitoring & Health Checks**

### **Health Check Configuration**
```csharp
// HealthChecks/GatewayHealthChecks.cs
public static class GatewayHealthChecks
{
    public static IServiceCollection AddGatewayHealthChecks(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHealthChecks()
            .AddCheck("self", () => HealthCheckResult.Healthy("API Gateway is running"))
            .AddCheck<DownstreamServicesHealthCheck>("downstream-services")
            .AddCheck<DatabaseHealthCheck>("database")
            .AddCheck<RedisHealthCheck>("redis");

        return services;
    }
}

public class DownstreamServicesHealthCheck : IHealthCheck
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var services = new[]
        {
            ("UserService", GetUserServiceUrl()),
            ("FileStorageService", GetFileStorageServiceUrl()),
            ("LeadService", GetLeadServiceUrl()),
            ("PaymentService", GetPaymentServiceUrl()),
            ("OrderService", GetOrderServiceUrl())
        };

        var results = new Dictionary<string, object>();
        var hasUnhealthyService = false;

        foreach (var (serviceName, serviceUrl) in services)
        {
            try
            {
                using var client = _httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(5);
                
                var response = await client.GetAsync($"{serviceUrl}/health", cancellationToken);
                var isHealthy = response.IsSuccessStatusCode;
                
                results[serviceName] = new { Status = isHealthy ? "Healthy" : "Unhealthy", Url = serviceUrl };
                
                if (!isHealthy)
                    hasUnhealthyService = true;
            }
            catch (Exception ex)
            {
                results[serviceName] = new { Status = "Unhealthy", Error = ex.Message, Url = serviceUrl };
                hasUnhealthyService = true;
            }
        }

        return hasUnhealthyService
            ? HealthCheckResult.Degraded("Some downstream services are unhealthy", data: results)
            : HealthCheckResult.Healthy("All downstream services are healthy", data: results);
    }
}
```

## 🚨 **Error Handling**

### **Global Exception Handler**
```csharp
// Middleware/GlobalExceptionMiddleware.cs
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unhandled exception occurred");
            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        var (statusCode, message) = exception switch
        {
            ServiceUnavailableException => (503, "Service temporarily unavailable"),
            TimeoutException => (408, "Request timeout"),
            UnauthorizedAccessException => (401, "Unauthorized"),
            ArgumentException => (400, "Bad request"),
            _ => (500, "Internal server error")
        };

        context.Response.StatusCode = statusCode;

        var response = new
        {
            error = new
            {
                message = message,
                statusCode = statusCode,
                timestamp = DateTime.UtcNow
            }
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(response));
    }
}
```

## 🔗 **Related Documentation**

- [Cross-Service Communication](../../integration/Cross-Service-Communication.md) - Service communication patterns
- [Monitoring and Logging](../../operations/Monitoring-Logging.md) - Gateway monitoring
- [Deployment Guide](../../operations/Deployment-Guide.md) - Gateway deployment
- [Constants and Configuration](../../reference/Constants-and-Configuration.md) - Gateway configuration
