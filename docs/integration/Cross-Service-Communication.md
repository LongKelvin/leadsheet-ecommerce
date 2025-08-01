# Cross-Service Communication

Comprehensive guide for HTTP-based communication patterns between microservices in the LeadSheet E-commerce platform.

## 📋 **Overview**

The LeadSheet E-commerce platform uses **HTTP-based communication** for synchronous operations between services, complementing the event-driven architecture for coordination and data consistency.

## 🏗️ **Service Discovery Pattern**

### **IServiceUriProvider Interface**

Central service discovery following coding instructions:

```csharp
public interface IServiceUriProvider
{
    string GetServiceUri(string serviceName);
    bool IsServiceAvailable(string serviceName);
}

public class ServiceUriProvider : IServiceUriProvider
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<ServiceUriProvider> _logger;

    public string GetServiceUri(string serviceName)
    {
        // Environment-aware URI resolution
        var isDockerEnvironment = Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true" ||
                                   Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Docker";

        var uriKey = $"Services:{serviceName}:BaseUrl";
        var uri = _configuration[uriKey];
        
        if (string.IsNullOrEmpty(uri))
        {
            // Fallback to default ports based on environment
            uri = isDockerEnvironment 
                ? GetDockerServiceUri(serviceName)
                : GetDevelopmentServiceUri(serviceName);
        }

        return uri;
    }
}
```

### **Service Names Constants**

```csharp
public static class ServiceNames
{
    public const string ApiGateway = "ApiGateway";
    public const string UserService = "UserService";
    public const string FileStorageService = "FileStorageService";
    public const string LeadService = "LeadService";
    public const string PaymentService = "PaymentService";
    public const string OrderService = "OrderService";
}

public static class ServicePorts
{
    // Development ports (launchSettings.json)
    public static readonly Dictionary<string, int> Development = new()
    {
        [ServiceNames.ApiGateway] = 5041,
        [ServiceNames.UserService] = 5134,
        [ServiceNames.FileStorageService] = 5240,
        [ServiceNames.LeadService] = 5085,
        [ServiceNames.PaymentService] = 5141,
        [ServiceNames.OrderService] = 5094
    };

    // Docker container ports
    public static readonly Dictionary<string, int> Docker = new()
    {
        [ServiceNames.ApiGateway] = 8000,
        [ServiceNames.UserService] = 5000,
        [ServiceNames.FileStorageService] = 5004,
        [ServiceNames.LeadService] = 5001,
        [ServiceNames.PaymentService] = 5002,
        [ServiceNames.OrderService] = 5003
    };
}
```

## 🔧 **HttpClient Configuration**

### **Service Communication Registration**

Following the coding instructions pattern:

```csharp
public static IServiceCollection AddServiceCommunication(this IServiceCollection services, IConfiguration configuration)
{
    // Register service discovery
    services.AddSingleton<IServiceUriProvider, ServiceUriProvider>();

    // Configure HttpClients for each service
    services.AddHttpClient(ServiceNames.FileStorageService, (serviceProvider, client) =>
    {
        var uriProvider = serviceProvider.GetRequiredService<IServiceUriProvider>();
        client.BaseAddress = new Uri(uriProvider.GetServiceUri(ServiceNames.FileStorageService));
        client.Timeout = TimeSpan.FromMinutes(5); // Large files need longer timeout
    })
    .ConfigureHttpClientForDevelopment(); // SSL bypass for development

    services.AddHttpClient(ServiceNames.UserService, (serviceProvider, client) =>
    {
        var uriProvider = serviceProvider.GetRequiredService<IServiceUriProvider>();
        client.BaseAddress = new Uri(uriProvider.GetServiceUri(ServiceNames.UserService));
        client.Timeout = TimeSpan.FromSeconds(30);
    })
    .ConfigureHttpClientForDevelopment();

    return services;
}
```

### **Development SSL Configuration**

```csharp
public static IHttpClientBuilder ConfigureHttpClientForDevelopment(this IHttpClientBuilder builder)
{
    return builder.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        ServerCertificateCustomValidationCallback = (sender, cert, chain, sslPolicyErrors) =>
        {
            // Only bypass SSL in development
            var isDevelopment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Development";
            return isDevelopment || sslPolicyErrors == SslPolicyErrors.None;
        }
    });
}
```

## 🛠️ **Communication Patterns**

### **1. File Upload (UserService → FileStorageService)**

Complete implementation following the coding instructions:

```csharp
public class UpdateUserProfileImageHandler : IRequestHandler<UpdateUserProfileImageCommand, Result<string>>
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IUserRepository _userRepository;
    private readonly ILogger<UpdateUserProfileImageHandler> _logger;

    public async Task<Result<string>> Handle(UpdateUserProfileImageCommand request, CancellationToken cancellationToken)
    {
        try
        {
            // 1. Validate user exists
            var user = await _userRepository.GetByIdAsync(request.UserId);
            if (user == null)
                return Result<string>.Failure("User not found");

            // 2. Prepare multipart content
            var fileStorageClient = _httpClientFactory.CreateClient(ServiceNames.FileStorageService);
            
            using var content = new MultipartFormDataContent();
            content.Add(new StreamContent(request.ImageFile.OpenReadStream()), "file", request.ImageFile.FileName);
            content.Add(new StringContent(request.UserId.ToString()), "userId");
            content.Add(new StringContent(FileConstants.UserFilePurposes.Avatar), "purpose");
            content.Add(new StringContent(FileConstants.EntityTypes.User), "entityType");
            content.Add(new StringContent(request.UserId.ToString()), "entityId");

            // 3. Add authorization if needed
            var authToken = GetCurrentUserToken();
            if (!string.IsNullOrEmpty(authToken))
            {
                fileStorageClient.DefaultRequestHeaders.Authorization = 
                    new AuthenticationHeaderValue("Bearer", authToken);
            }

            // 4. Upload with error handling
            var response = await fileStorageClient.PostAsync("/api/files/upload", content, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("FileStorageService upload failed: {StatusCode} - {Error}", 
                    response.StatusCode, errorContent);
                return Result<string>.Failure("File upload failed");
            }

            var fileResponse = await response.Content.ReadFromJsonAsync<FileResponseDto>(cancellationToken: cancellationToken);
            
            _logger.LogInformation("Profile image upload initiated for user {UserId}. FileId: {FileId}", 
                request.UserId, fileResponse.FileId);

            return Result<string>.Success(fileResponse.ObjectKey, "Profile image upload successful. Processing...");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Network error during file upload for user {UserId}", request.UserId);
            return Result<string>.Failure("Network error during upload");
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogError(ex, "Upload timeout for user {UserId}", request.UserId);
            return Result<string>.Failure("Upload timed out");
        }
    }
}
```

### **2. User Validation (FileStorageService → UserService)**

```csharp
public class UserValidationService : IUserValidationService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<UserValidationService> _logger;

    public async Task<bool> ValidateUserAsync(Guid userId, string authToken, CancellationToken cancellationToken = default)
    {
        try
        {
            var userServiceClient = _httpClientFactory.CreateClient(ServiceNames.UserService);
            
            // Set authorization header
            userServiceClient.DefaultRequestHeaders.Authorization = 
                new AuthenticationHeaderValue("Bearer", authToken);

            // Call user validation endpoint
            var response = await userServiceClient.GetAsync($"/api/users/{userId}/validate", cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var validationResult = await response.Content.ReadFromJsonAsync<UserValidationResponse>(cancellationToken: cancellationToken);
                return validationResult?.IsValid ?? false;
            }

            _logger.LogWarning("User validation failed for {UserId}: {StatusCode}", userId, response.StatusCode);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating user {UserId}", userId);
            return false;
        }
    }
}
```

### **3. Order Processing (OrderService → FileStorageService)**

```csharp
public class ProcessOrderHandler : IRequestHandler<ProcessOrderCommand, OrderResponseDto>
{
    public async Task<OrderResponseDto> Handle(ProcessOrderCommand request, CancellationToken cancellationToken)
    {
        // 1. Create order entity
        var order = new Order(request.UserId, request.Items);
        await _orderRepository.SaveAsync(order);

        // 2. Create delivery files for each leadsheet
        var fileStorageClient = _httpClientFactory.CreateClient(ServiceNames.FileStorageService);
        
        foreach (var item in request.Items.Where(i => i.Type == "leadsheet"))
        {
            var watermarkRequest = new CreateWatermarkedFileRequest
            {
                SourceLeadsheetId = item.LeadsheetId,
                BuyerId = request.UserId,
                OrderId = order.Id,
                EntityType = "order",
                EntityId = order.Id,
                Purpose = "delivery",
                WatermarkText = $"Licensed to: {request.UserEmail}",
                LicenseType = request.LicenseType
            };

            var response = await fileStorageClient.PostAsync("/api/files/create-watermarked", 
                JsonContent.Create(watermarkRequest), cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                var deliveryFile = await response.Content.ReadFromJsonAsync<FileResponseDto>(cancellationToken: cancellationToken);
                order.AddDeliveryFile(item.LeadsheetId, deliveryFile.FileId, deliveryFile.ObjectKey);
            }
            else
            {
                _logger.LogError("Failed to create delivery file for leadsheet {LeadsheetId} in order {OrderId}", 
                    item.LeadsheetId, order.Id);
            }
        }

        await _orderRepository.UpdateAsync(order);
        return OrderMapper.ToResponseDto(order);
    }
}
```

## 🔒 **Authentication and Authorization**

### **JWT Token Propagation**

```csharp
public class JwtTokenPropagationHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        // Extract JWT token from current request
        var httpContext = _httpContextAccessor.HttpContext;
        var token = httpContext?.Request.Headers.Authorization?.Parameter;

        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await base.SendAsync(request, cancellationToken);
    }
}

// Registration
services.AddHttpClient(ServiceNames.FileStorageService)
    .AddHttpMessageHandler<JwtTokenPropagationHandler>();
```

### **Service-to-Service Authentication**

```csharp
public class ServiceAuthenticationHandler : DelegatingHandler
{
    private readonly IServiceTokenProvider _tokenProvider;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        // Get service-to-service token (OAuth2 client credentials)
        var token = await _tokenProvider.GetServiceTokenAsync(cancellationToken);
        
        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
```

## 📊 **API Client Patterns**

### **Typed HTTP Client**

```csharp
public interface IFileStorageClient
{
    Task<FileResponseDto> UploadFileAsync(UploadFileRequest request, CancellationToken cancellationToken = default);
    Task<FileResponseDto> CreateWatermarkedFileAsync(CreateWatermarkedFileRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteFileAsync(Guid fileId, CancellationToken cancellationToken = default);
}

public class FileStorageClient : IFileStorageClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<FileStorageClient> _logger;

    public FileStorageClient(HttpClient httpClient, ILogger<FileStorageClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<FileResponseDto> UploadFileAsync(UploadFileRequest request, CancellationToken cancellationToken = default)
    {
        using var content = new MultipartFormDataContent();
        content.Add(new StreamContent(request.File.OpenReadStream()), "file", request.File.FileName);
        content.Add(new StringContent(request.UserId.ToString()), "userId");
        content.Add(new StringContent(request.Purpose), "purpose");
        content.Add(new StringContent(request.EntityType), "entityType");
        content.Add(new StringContent(request.EntityId.ToString()), "entityId");

        var response = await _httpClient.PostAsync("/api/files/upload", content, cancellationToken);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<FileResponseDto>(cancellationToken: cancellationToken) 
               ?? throw new InvalidOperationException("Failed to deserialize file response");
    }
}

// Registration
services.AddHttpClient<IFileStorageClient, FileStorageClient>((serviceProvider, client) =>
{
    var uriProvider = serviceProvider.GetRequiredService<IServiceUriProvider>();
    client.BaseAddress = new Uri(uriProvider.GetServiceUri(ServiceNames.FileStorageService));
});
```

## 🔄 **Resilience Patterns**

### **Retry with Exponential Backoff**

```csharp
services.AddHttpClient(ServiceNames.FileStorageService)
    .AddPolicyHandler(GetRetryPolicy());

private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy()
{
    return Policy
        .HandleResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
        .Or<HttpRequestException>()
        .WaitAndRetryAsync(
            retryCount: 3,
            sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
            onRetry: (outcome, timespan, retryCount, context) =>
            {
                var logger = context.GetLogger();
                logger?.LogWarning("Retry {RetryCount} for {RequestUri} after {Delay}ms", 
                    retryCount, context.OperationKey, timespan.TotalMilliseconds);
            });
}
```

### **Circuit Breaker**

```csharp
services.AddHttpClient(ServiceNames.FileStorageService)
    .AddPolicyHandler(GetCircuitBreakerPolicy());

private static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy()
{
    return Policy
        .HandleResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
        .CircuitBreakerAsync(
            handledEventsAllowedBeforeBreaking: 5,
            durationOfBreak: TimeSpan.FromSeconds(30),
            onBreak: (result, timespan) =>
            {
                // Log circuit breaker opening
            },
            onReset: () =>
            {
                // Log circuit breaker closing
            });
}
```

## 🧪 **Testing Patterns**

### **HttpClient Testing with MockHttpMessageHandler**

```csharp
[Fact]
public async Task UploadFile_ShouldReturnSuccess_WhenFileStorageServiceRespondsOk()
{
    // Arrange
    var mockHandler = new MockHttpMessageHandler();
    var expectedResponse = new FileResponseDto 
    { 
        FileId = Guid.NewGuid(), 
        ObjectKey = "users/test-user/avatar/test-file.png" 
    };

    mockHandler
        .When(HttpMethod.Post, "*/api/files/upload")
        .Respond("application/json", JsonSerializer.Serialize(expectedResponse));

    var httpClient = new HttpClient(mockHandler) 
    { 
        BaseAddress = new Uri("http://localhost:5240") 
    };

    var fileStorageClient = new FileStorageClient(httpClient, Mock.Of<ILogger<FileStorageClient>>());

    // Act
    var result = await fileStorageClient.UploadFileAsync(new UploadFileRequest 
    { 
        File = CreateTestFile(), 
        UserId = Guid.NewGuid() 
    });

    // Assert
    result.Should().NotBeNull();
    result.FileId.Should().Be(expectedResponse.FileId);
}
```

### **Integration Testing with Test Containers**

```csharp
[Collection("Integration")]
public class CrossServiceIntegrationTests : IClassFixture<IntegrationTestFixture>
{
    [Fact]
    public async Task UserService_CanUploadFile_ToFileStorageService()
    {
        // Arrange
        var userServiceClient = _fixture.CreateUserServiceClient();
        var fileStorageServiceClient = _fixture.CreateFileStorageServiceClient();

        // Ensure both services are running
        await _fixture.WaitForServiceHealthy(ServiceNames.UserService);
        await _fixture.WaitForServiceHealthy(ServiceNames.FileStorageService);

        // Act
        var uploadResult = await userServiceClient.UploadProfileImageAsync(CreateTestImageFile());

        // Assert
        uploadResult.Should().NotBeNull();
        uploadResult.ObjectKey.Should().StartWith("users/");
    }
}
```

## 📋 **Configuration Examples**

### **appsettings.json (Development)**

```json
{
  "Services": {
    "UserService": {
      "BaseUrl": "https://localhost:5134"
    },
    "FileStorageService": {
      "BaseUrl": "https://localhost:5240"
    },
    "LeadService": {
      "BaseUrl": "https://localhost:5085"
    }
  },
  "HttpClients": {
    "DefaultTimeout": "00:00:30",
    "FileUploadTimeout": "00:05:00"
  }
}
```

### **appsettings.Docker.json**

```json
{
  "Services": {
    "UserService": {
      "BaseUrl": "http://userservice:5000"
    },
    "FileStorageService": {
      "BaseUrl": "http://filestorageservice:5004"
    },
    "LeadService": {
      "BaseUrl": "http://leadservice:5001"
    }
  }
}
```

## 🚨 **Common Issues and Solutions**

### **1. SSL Certificate Issues in Development**
**Problem**: HTTPS calls fail with certificate validation errors
**Solution**: Use `ConfigureHttpClientForDevelopment()` extension

### **2. Service Discovery Failures**
**Problem**: Services can't locate each other
**Solution**: Verify `IServiceUriProvider` configuration and environment variables

### **3. Authentication Token Propagation**
**Problem**: Service-to-service calls fail authentication
**Solution**: Implement `JwtTokenPropagationHandler` or service token provider

### **4. Timeout Issues with Large Files**
**Problem**: File uploads timeout
**Solution**: Configure longer timeouts for FileStorageService client

## 🔗 **Related Documentation**

- [Event-Driven Architecture](Event-Driven-Architecture.md) - Asynchronous communication patterns
- [FileStorageService Integration](../services/FileStorageService/Integration-Guide.md) - File upload patterns
- [Constants and Configuration](../reference/Constants-and-Configuration.md) - Service constants
