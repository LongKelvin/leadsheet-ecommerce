# Immediate Fix: FileStorageService URL Generation

## 🎯 **Root Cause Identified**

The `MinioFileStorageService.GenerateSecureUrlAsync()` method is generating presigned URLs pointing directly to MinIO storage (`localhost:9000`) instead of gateway-routed URLs (`localhost:5041/api/files/{fileId}`).

**Current Flow:**
```
FileUrlResolver → FileStorageService → MinIO.PresignedGetObjectAsync() 
→ Returns: "http://localhost:9000/bucket/object?X-Amz-..."
```

**Required Flow:**
```
FileUrlResolver → FileStorageService → Generate Gateway URL
→ Returns: "http://localhost:5041/api/files/{fileId}"
```

## 🔧 **Solution: Modified URL Generation Strategy**

Instead of returning direct MinIO presigned URLs, the FileStorageService should return gateway-routed URLs that point to its own download endpoint through the API Gateway.

### **Step 1: Update DownloadFileHandler**

The handler should return a gateway-routed URL instead of a direct MinIO URL:

```csharp
// FileStorageService.Application/Features/Files/Download/DownloadFileHandler.cs

public async Task<FileResponseDto> Handle(DownloadFileQuery request, CancellationToken cancellationToken)
{
    var isAuthorized = await _userServiceClient.ValidateUserAsync(request.UserId.ToString(), request.AuthToken);

    if (!isAuthorized)
        throw new AccessDeniedException();

    // Retrieve meta-data
    var metadataEntity = await _metadataRepository.GetByIdAsync(request.FileId, cancellationToken) 
        ?? throw new FileStorageService.Domain.Exceptions.FileNotFoundException();

    // Instead of generating MinIO presigned URL, generate gateway-routed URL
    var gatewayBaseUrl = _configuration["ServiceUrls:ApiGateway"] ?? "http://localhost:5041";
    var gatewayUrl = $"{gatewayBaseUrl}/api/files/{request.FileId}";

    await _eventPublisher.PublishAsync(new FileAccessedEvent(request.FileId, request.UserId, DateTime.UtcNow), cancellationToken);

    var metadata = FileMapper.ToModel(metadataEntity);
    var response = FileMapper.ToFileResponseDto(metadata, gatewayUrl);
    return response;
}
```

### **Step 2: Update FilesController Download Endpoint**

The direct download endpoint should stream files from MinIO:

```csharp
// FileStorageService.Api/Controllers/FilesController.cs

/// <summary>Download a file directly (used by gateway routing)</summary>
[HttpGet("{id}")]
[ProducesResponseType(typeof(FileStream), StatusCodes.Status200OK)]
public async Task<IActionResult> Download(Guid id, [FromHeader(Name = "Authorization")] string authorization)
{
    var query = new DownloadFileStreamQuery
    {
        FileId = id,
        UserId = GetUserIdFromClaims(),
        AuthToken = string.IsNullOrEmpty(authorization) ? GetAuthTokenFromHeader() : authorization.Replace("Bearer ", "")
    };
    
    var result = await _mediator.Send(query);
    if (result == null)
        return NotFound();
    
    return File(result.Stream, result.ContentType, result.FileName);
}
```

### **Step 3: Create DownloadFileStreamQuery**

Create a new query that returns file stream instead of URL:

```csharp
// FileStorageService.Application/Features/Files/Download/DownloadFileStreamQuery.cs

public class DownloadFileStreamQuery : IRequest<FileStreamResult?>
{
    public Guid FileId { get; set; }
    public Guid UserId { get; set; }
    public string AuthToken { get; set; } = string.Empty;
}

public class FileStreamResult
{
    public Stream Stream { get; set; }
    public string ContentType { get; set; }
    public string FileName { get; set; }
}
```

### **Step 4: Create DownloadFileStreamHandler**

```csharp
// FileStorageService.Application/Features/Files/Download/DownloadFileStreamHandler.cs

public class DownloadFileStreamHandler : IRequestHandler<DownloadFileStreamQuery, FileStreamResult?>
{
    // ... dependencies ...

    public async Task<FileStreamResult?> Handle(DownloadFileStreamQuery request, CancellationToken cancellationToken)
    {
        var isAuthorized = await _userServiceClient.ValidateUserAsync(request.UserId.ToString(), request.AuthToken);

        if (!isAuthorized)
            throw new AccessDeniedException();

        var metadataEntity = await _metadataRepository.GetByIdAsync(request.FileId, cancellationToken);
        if (metadataEntity == null)
            return null;

        var objectKey = new ObjectKey(metadataEntity.Path);
        var stream = await _fileStorageService.DownloadFileAsync(objectKey, cancellationToken);

        await _eventPublisher.PublishAsync(new FileAccessedEvent(request.FileId, request.UserId, DateTime.UtcNow), cancellationToken);

        return new FileStreamResult
        {
            Stream = stream,
            ContentType = metadataEntity.ContentType,
            FileName = metadataEntity.OriginalName
        };
    }
}
```

## 🚀 **Quick Implementation Steps**

### **Immediate Fix (Option 1): Simple URL Replacement**

1. **Modify DownloadFileHandler** to inject IConfiguration
2. **Replace MinIO URL generation** with gateway URL construction
3. **Test with existing endpoints**

### **Complete Fix (Option 2): New Stream Endpoint**

1. **Create new query/handler** for file streaming
2. **Update controller** to support both URL and stream endpoints
3. **Configure API Gateway** routing for file access

## 🧪 **Testing Strategy**

### **Unit Tests**
```csharp
[Test]
public async Task DownloadFileHandler_Should_Return_Gateway_Url()
{
    // Arrange
    var handler = new DownloadFileHandler(/* dependencies */);
    var query = new DownloadFileQuery { FileId = testFileId };
    
    // Act
    var result = await handler.Handle(query);
    
    // Assert
    Assert.That(result.Url, Does.StartWith("http://localhost:5041/api/files/"));
}
```

### **Integration Tests**
```csharp
[Test]
public async Task File_Access_Through_Gateway_Should_Work()
{
    // 1. Upload file through FileStorageService
    // 2. Get user profile through UserService (should contain gateway URL)
    // 3. Download file through gateway URL
    // 4. Verify file content matches
}
```

## 📊 **Impact Analysis**

### **Changes Required**
- ✅ **Low Risk**: Configuration-based URL generation
- ✅ **Medium Risk**: New streaming endpoint creation
- ✅ **No Breaking Changes**: Existing APIs remain functional

### **Benefits**
- ✅ **Immediate Fix**: Resolves 404 errors in frontend
- ✅ **Architecture Compliance**: Follows microservice patterns
- ✅ **Security**: Centralized file access through gateway
- ✅ **Scalability**: Can add caching, CDN, rate limiting

### **Rollback Plan**
- **Option 1**: Revert to direct MinIO URLs if needed
- **Option 2**: Feature flag to switch between direct and gateway URLs
- **Option 3**: Environment-based configuration
