# FileStorageService Integration with LeadService

**Document Version**: 1.0  
**Date**: September 27, 2025  
**Branch**: feature/lead-service-crud  
**Status**: Planning Phase  

## 📋 **Executive Summary**

This document outlines the comprehensive integration plan between FileStorageService and LeadService to implement a modern file upload workflow with draft status management, pre-signed URLs, and event-driven confirmation patterns.

### **Current State**
- ✅ LeadService has complete REST API with CRUD operations
- ✅ FileStorageService has direct upload capabilities and event publishing
- ✅ Both services follow Clean Architecture + CQRS patterns
- ❌ Missing pre-signed upload URL generation for optimal UX
- ❌ No draft→ready workflow for leadsheet creation

### **Target State**
- Modern file upload workflow with pre-signed URLs
- Draft status management for leadsheets
- Event-driven file confirmation
- Seamless frontend integration
- Proper authorization and security

---

## 🏗️ **Current Architecture Analysis**

### **LeadService Architecture**
```
LeadService
├── Api Layer
│   ├── Controllers/LeadSheetsController.cs (✅ 7 CRUD endpoints)
│   ├── Controllers/FilesController.cs (🔧 placeholder, needs implementation)
│   └── Models/ (✅ DTOs and responses)
├── Application Layer
│   ├── Features/LeadSheets/ (✅ CQRS handlers)
│   ├── DTOs/ (✅ response models)
│   └── Events/ (❌ missing file event handlers)
├── Domain Layer
│   ├── Entities/LeadSheet.cs (✅ with file attachment support)
│   ├── Entities/LeadSheetFile.cs (🔧 needs FileId/ObjectKey)
│   └── Events/ (❌ missing status change events)
└── Infrastructure Layer
    ├── Data/LeadDbContext.cs (✅ EF Core configured)
    ├── Services/ (❌ missing FileStorageService client)
    └── Messaging/ (❌ missing RabbitMQ consumers)
```

### **FileStorageService Architecture**
```
FileStorageService
├── Api Layer
│   ├── Controllers/FilesController.cs (✅ upload/download/secure URLs)
│   └── Models/ (✅ request/response DTOs)
├── Application Layer
│   ├── Features/Files/Upload/ (✅ UploadFileHandler)
│   ├── DTOs/ (✅ FileResponseDto)
│   └── Events/ (✅ FileUploadedEvent publishing)
├── Domain Layer
│   ├── Interfaces/IFileStorageService.cs (🔧 missing pre-signed upload)
│   ├── Entities/FileMetadata.cs (✅ rich metadata model)
│   └── ValueObjects/ (✅ ObjectKey, ContentType, FileSize)
└── Infrastructure Layer
    ├── Storage/MinIO/MinioFileStorageService.cs (🔧 missing upload URLs)
    ├── Messaging/ (✅ RabbitMQ event publishing)
    └── Data/ (✅ metadata persistence)
```

---

## 🎯 **Business Requirements**

### **User Story: Leadsheet Creation with Files**
```
As a composer,
I want to create a leadsheet with attached files (PDF score, audio preview)
So that customers can purchase and download my musical works.

Acceptance Criteria:
- Leadsheet starts in Draft status
- Multiple file uploads supported (main score, audio preview, thumbnail)
- Files upload directly to storage (not through backend)
- Leadsheet transitions to Ready when files confirmed
- Only Ready leadsheets appear in catalog
- Failed uploads don't leave orphaned records
```

### **Technical Requirements**

#### **File Upload Flow**
1. **Create Leadsheet** → Returns pre-signed upload URLs
2. **Upload Files** → Direct to MinIO via pre-signed URLs
3. **Confirm Files** → Events trigger status transition
4. **Publish Leadsheet** → Available in catalog

#### **Security Requirements**
- JWT authentication for all operations
- File ownership validation
- Secure pre-signed URLs with expiration
- Proper CORS configuration for direct uploads

#### **Performance Requirements**
- File uploads don't block API responses
- Concurrent file uploads supported
- Event processing under 2 seconds
- Pre-signed URLs valid for 15 minutes

---

## 🔍 **Technical Gap Analysis**

### **FileStorageService Gaps**

#### **1. Missing Pre-signed Upload URLs**
**Current State**: Only supports direct uploads via `/api/files/upload`
```csharp
// Current: Backend receives and processes file
POST /api/files/upload (multipart/form-data)
```

**Required State**: Generate pre-signed URLs for direct client uploads
```csharp
// Needed: Pre-signed URL generation
POST /api/files/upload-url
{
  "fileName": "autumn-leaves.pdf",
  "contentType": "application/pdf",
  "entityType": "leadsheet",
  "entityId": "550e8400-e29b-41d4-a716-446655440000",
  "purpose": "main"
}

// Response:
{
  "uploadUrl": "https://minio:9000/leadsheet-files/...",
  "fileId": "uuid",
  "expiresAt": "2025-09-27T15:30:00Z"
}
```

#### **2. Interface Enhancement Needed**
```csharp
public interface IFileStorageService
{
    // ✅ Existing methods
    Task<string> UploadFileAsync(...);
    Task<string> GenerateSecureUrlAsync(...);
    
    // ❌ Missing method
    Task<PreSignedUploadResponse> GenerateUploadUrlAsync(
        ObjectKey objectKey, 
        ContentType contentType, 
        TimeSpan validFor, 
        CancellationToken cancellationToken = default);
}
```

### **LeadService Integration Gaps**

#### **1. Missing HTTP Client**
- No IFileStorageClient interface
- No service discovery configuration
- No Polly retry policies

#### **2. Domain Model Enhancements**
```csharp
public class LeadSheet
{
    // ❌ Missing status management
    public LeadSheetStatus Status { get; private set; } // Draft, Ready, Published
    
    // ❌ Missing domain events
    public void TransitionToReady() 
    {
        Status = LeadSheetStatus.Ready;
        // Raise LeadSheetStatusChangedEvent
    }
}

public class LeadSheetFile
{
    // ❌ Missing FileStorageService integration
    public Guid? FileId { get; private set; }      // From FileStorageService
    public string? ObjectKey { get; private set; }  // MinIO path
    public bool IsConfirmed { get; private set; }   // Upload confirmed
}
```

#### **3. Missing Event Handling**
- No FileUploadedIntegrationEventHandler
- No RabbitMQ consumer configuration
- No event filtering by entity type

---

## 🛠️ **Proposed Solution Architecture**

### **Workflow Sequence**
```mermaid
sequenceDiagram
    participant F as Frontend
    participant LS as LeadService
    participant FS as FileStorageService
    participant MQ as RabbitMQ
    participant MinIO
    
    F->>LS: POST /api/leadsheets (metadata only)
    LS-->>F: 201 Created (Draft status + upload URLs)
    
    F->>FS: POST /api/files/upload-url
    FS-->>F: Pre-signed upload URL
    
    F->>MinIO: PUT direct upload
    MinIO-->>F: Upload success
    
    MinIO->>FS: Upload notification
    FS->>MQ: Publish FileUploadedEvent
    
    MQ->>LS: Consume FileUploadedEvent
    LS->>LS: Update LeadSheet status Draft→Ready
```

### **Component Integration Map**
```
┌─────────────────────────────────────────────────────────────┐
│                       Frontend                              │
└─────────────┬───────────────┬───────────────────────────────┘
              │               │
    ┌─────────▼──────┐ ┌─────▼─────────────────────────────────┐
    │   LeadService   │ │        FileStorageService           │
    │                 │ │                                     │
    │ ┌─────────────┐ │ │ ┌─────────────┐ ┌─────────────────┐ │
    │ │ LeadSheets  │ │ │ │    Files    │ │  Pre-signed     │ │
    │ │ Controller  │ │ │ │ Controller  │ │  URLs           │ │
    │ └─────────────┘ │ │ └─────────────┘ └─────────────────┘ │
    │        │        │ │        │               │          │ │
    │ ┌──────▼──────┐ │ │ ┌──────▼─────┐ ┌──────▼────────────┐ │
    │ │   Domain    │ │ │ │  Upload    │ │    MinIO          │ │
    │ │  LeadSheet  │ │ │ │  Handler   │ │   Storage         │ │
    │ └─────────────┘ │ │ └────────────┘ └───────────────────┘ │
    └─────────┬───────┘ └─────────┬─────────────────────────────┘
              │                   │
    ┌─────────▼───────────────────▼─────────────────────────────┐
    │                 RabbitMQ Events                          │
    │  FileUploadedEvent, LeadSheetStatusChangedEvent         │
    └─────────────────────────────────────────────────────────┘
```

---

## 📋 **Implementation Plan**

### **Phase 1: FileStorageService Enhancement**
**Estimated Effort**: 2-3 days

#### **Task 2.1: Add Pre-signed Upload Interface**
- Extend `IFileStorageService` with `GenerateUploadUrlAsync`
- Create `PreSignedUploadResponse` DTO
- Update MinioFileStorageService implementation

#### **Task 2.2: Add Upload URL Endpoint**
- Create `GenerateUploadUrlRequest/Response` models
- Add `/api/files/upload-url` endpoint in FilesController
- Implement request validation and security

#### **Task 2.3: Update File Confirmation**
- Modify upload confirmation to handle pre-signed uploads
- Ensure FileUploadedEvent includes proper metadata
- Add file existence validation

### **Phase 2: LeadService Domain Updates**
**Estimated Effort**: 2-3 days

#### **Task 3.1: Domain Model Enhancement**
```csharp
public enum LeadSheetStatus 
{ 
    Draft = 0, 
    Ready = 1, 
    Published = 2, 
    Archived = 3 
}

public class LeadSheet : AggregateRoot
{
    public LeadSheetStatus Status { get; private set; }
    
    public void TransitionToReady()
    {
        if (Status != LeadSheetStatus.Draft)
            throw new InvalidOperationException("Can only transition from Draft to Ready");
            
        if (!HasRequiredFiles())
            throw new InvalidOperationException("Missing required files");
            
        Status = LeadSheetStatus.Ready;
        RaiseEvent(new LeadSheetStatusChangedEvent(Id, LeadSheetStatus.Draft, LeadSheetStatus.Ready));
    }
    
    private bool HasRequiredFiles() => 
        LeadSheetFiles.Any(f => f.Purpose == "main" && f.IsConfirmed);
}
```

#### **Task 3.2: File Entity Integration**
```csharp
public class LeadSheetFile : Entity
{
    public Guid FileId { get; private set; }        // FileStorageService ID
    public string ObjectKey { get; private set; }   // MinIO path
    public bool IsConfirmed { get; private set; }   // Upload confirmed
    public DateTime? ConfirmedAt { get; private set; }
    
    public void ConfirmUpload(Guid fileId, string objectKey)
    {
        FileId = fileId;
        ObjectKey = objectKey;
        IsConfirmed = true;
        ConfirmedAt = DateTime.UtcNow;
    }
}
```

### **Phase 3: Service Integration**
**Estimated Effort**: 3-4 days

#### **Task 1: HTTP Client Implementation**
```csharp
public interface IFileStorageClient
{
    Task<PreSignedUploadResponse> GenerateUploadUrlAsync(GenerateUploadUrlRequest request);
    Task<SecureUrlResponse> GetSecureDownloadUrlAsync(Guid fileId);
    Task<bool> DeleteFileAsync(Guid fileId);
}

public class FileStorageClient : IFileStorageClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<FileStorageClient> _logger;
    
    // Implementation with Polly retry policies
}
```

#### **Task 5: Event Handler Implementation**
```csharp
public class FileUploadedIntegrationEventHandler : INotificationHandler<FileUploadedIntegrationEvent>
{
    public async Task Handle(FileUploadedIntegrationEvent eventData, CancellationToken cancellationToken)
    {
        // Filter for leadsheet entities only
        if (eventData.EntityType != "leadsheet") return;
        
        // Find leadsheet and confirm file upload
        var leadSheet = await _repository.GetByIdAsync(eventData.EntityId);
        var file = leadSheet.LeadSheetFiles.FirstOrDefault(f => f.Purpose == eventData.Purpose);
        
        file?.ConfirmUpload(eventData.FileId, eventData.ObjectKey);
        
        // Check if leadsheet should transition to Ready
        if (leadSheet.Status == LeadSheetStatus.Draft && leadSheet.HasRequiredFiles())
        {
            leadSheet.TransitionToReady();
        }
        
        await _repository.UpdateAsync(leadSheet);
    }
}
```

### **Phase 4: API Updates**
**Estimated Effort**: 2-3 days

#### **Task 8: Controller Modifications**
```csharp
[HttpPost]
public async Task<ActionResult<CreateLeadSheetResponse>> CreateLeadSheet(CreateLeadSheetRequest request)
{
    // Create leadsheet in Draft status
    var command = new CreateLeadSheetCommand { ...request, Status = LeadSheetStatus.Draft };
    var result = await _mediator.Send(command);
    
    // Generate upload URLs for required files
    var uploadUrls = new Dictionary<string, string>();
    
    if (request.RequiresMainFile)
    {
        var mainFileUrl = await _fileStorageClient.GenerateUploadUrlAsync(new GenerateUploadUrlRequest
        {
            EntityType = "leadsheet",
            EntityId = result.Id,
            Purpose = "main",
            ContentType = "application/pdf"
        });
        uploadUrls["mainFile"] = mainFileUrl.UploadUrl;
    }
    
    return Ok(new CreateLeadSheetResponse
    {
        LeadSheet = result,
        UploadUrls = uploadUrls,
        Status = "draft",
        Message = "Leadsheet created. Upload files to complete."
    });
}
```

### **Phase 5: Infrastructure Configuration**
**Estimated Effort**: 1-2 days

#### **Task 7: RabbitMQ Consumer Setup**
```csharp
// Program.cs
builder.Services.Configure<RabbitMQOptions>(options =>
{
    var hostKey = configuration["RabbitMQ:Host"];
    options.HostName = GetConfigValue(configuration, hostKey, "localhost");
    options.ExchangeName = "filestorage.events";
    options.QueueName = "leadservice.file.uploaded";
});

builder.Services.AddHostedService<FileUploadedEventConsumer>();
```

#### **Service Discovery Configuration**
```csharp
builder.Services.AddHttpClient<IFileStorageClient, FileStorageClient>((serviceProvider, client) =>
{
    var uriProvider = serviceProvider.GetRequiredService<IServiceUriProvider>();
    client.BaseAddress = new Uri(uriProvider.GetServiceUri(ServiceNames.FileStorageService));
    client.Timeout = TimeSpan.FromMinutes(5);
})
.AddPolicyHandler(GetRetryPolicy())
.AddPolicyHandler(GetCircuitBreakerPolicy());
```

---

## 🚨 **Risk Assessment**

### **High Risk Items**
1. **File Upload Race Conditions**
   - Multiple concurrent uploads could cause status conflicts
   - **Mitigation**: Implement optimistic concurrency control

2. **Event Processing Failures**
   - Failed event consumption could leave leadsheets in Draft forever
   - **Mitigation**: Dead letter queue + retry mechanisms

3. **Pre-signed URL Security**
   - URLs could be intercepted or misused
   - **Mitigation**: Short expiry times, CORS validation

### **Medium Risk Items**
1. **Database Schema Changes**
   - Adding Status enum requires migration
   - **Mitigation**: Backward-compatible migration scripts

2. **Service Dependencies**
   - FileStorageService downtime affects leadsheet creation
   - **Mitigation**: Graceful degradation, queue file operations

### **Low Risk Items**
1. **Performance Impact**
   - Additional HTTP calls for file operations
   - **Mitigation**: Async processing, caching

---

## 🧪 **Testing Strategy**

### **Unit Tests**
- LeadSheet domain logic and state transitions
- Event handlers and business rules
- File upload URL generation
- HTTP client retry policies

### **Integration Tests**
```csharp
[Fact]
public async Task CreateLeadSheetWithFiles_ShouldCompleteWorkflow()
{
    // 1. Create leadsheet (Draft status)
    var createResponse = await _leadSheetClient.CreateAsync(request);
    createResponse.Status.Should().Be("draft");
    createResponse.UploadUrls.Should().ContainKey("mainFile");
    
    // 2. Simulate file upload via pre-signed URL
    await UploadFileToPresignedUrl(createResponse.UploadUrls["mainFile"], testPdfFile);
    
    // 3. Wait for event processing
    await WaitForEventProcessing();
    
    // 4. Verify status transition
    var leadSheet = await _leadSheetClient.GetByIdAsync(createResponse.LeadSheet.Id);
    leadSheet.Status.Should().Be("ready");
    leadSheet.LeadSheetFiles.Should().Contain(f => f.IsConfirmed);
}
```

### **End-to-End Tests**
- Complete workflow from creation to download
- File upload failure scenarios
- Event processing resilience
- Security validation

---

## 📊 **Success Metrics**

### **Performance Metrics**
- Leadsheet creation: < 500ms (excluding file uploads)
- Event processing: < 2 seconds
- File upload URL generation: < 200ms
- File download URL generation: < 100ms

### **Business Metrics**
- Successful leadsheet creation rate: > 95%
- File upload completion rate: > 90%
- User abandonment during upload: < 10%

### **Technical Metrics**
- Event processing success rate: > 99%
- HTTP client retry success rate: > 95%
- Database migration success: 100%

---

## 📅 **Project Timeline**

| Phase | Duration | Dependencies | Deliverables |
|-------|----------|--------------|--------------|
| **Phase 1**: FileStorageService Enhancement | 2-3 days | None | Pre-signed upload URLs |
| **Phase 2**: LeadService Domain Updates | 2-3 days | Phase 1 | Domain models + events |
| **Phase 3**: Service Integration | 3-4 days | Phase 1,2 | HTTP client + event handlers |
| **Phase 4**: API Updates | 2-3 days | Phase 3 | Updated controllers |
| **Phase 5**: Infrastructure | 1-2 days | Phase 4 | RabbitMQ configuration |
| **Testing & Documentation** | 2 days | Phase 5 | Complete test suite |

**Total Estimated Effort**: 12-17 days  
**Recommended Team Size**: 2-3 developers  
**Critical Path**: Phase 1 → Phase 3 → Phase 4

---

## 🤝 **Decision Points for Team Discussion**

### **1. Pre-signed URLs vs Direct Upload**
**Question**: Should we implement pre-signed URLs now or start with direct uploads?

**Option A - Pre-signed URLs (Recommended)**
- ✅ Better user experience (faster uploads)
- ✅ Reduced server load
- ✅ More scalable architecture
- ❌ More complex implementation
- ❌ Requires FileStorageService enhancement

**Option B - Direct Upload (Simpler)**
- ✅ Uses existing FileStorageService APIs
- ✅ Faster initial implementation
- ✅ Simpler error handling
- ❌ Poor user experience for large files
- ❌ Server bandwidth consumption

### **2. Draft Status Implementation**
**Question**: How should we handle leadsheet status transitions?

**Options**:
- **Immediate**: Leadsheet becomes Ready as soon as one file is uploaded
- **Conservative**: Leadsheet requires all specified files before Ready
- **Flexible**: Configurable per leadsheet type

### **3. Event Processing Strategy**
**Question**: How should we handle event processing failures?

**Options**:
- **Retry**: Automatic retry with exponential backoff
- **Manual**: Admin interface for failed event recovery
- **Hybrid**: Automatic retry + manual fallback

### **4. File Validation**
**Question**: Where should file validation occur?

**Options**:
- **Frontend**: Client-side validation before upload
- **Pre-signed**: Validation during URL generation
- **Post-upload**: Validation after upload completion
- **Multi-layer**: Combination of above

---

## 📚 **Reference Documentation**

### **Related Documents**
- [Constants and Configuration](../reference/Constants-and-Configuration.md)
- [Event-Driven Architecture](Event-Driven-Architecture.md)
- [Cross-Service Communication](Cross-Service-Communication.md)
- [FileStorageService Integration Guide](../services/FileStorageService/Integration-Guide.md)

### **API References**
- [API Endpoints Reference](../reference/API-Endpoints.md)
- [LeadService OpenAPI Specification](../../src/backend/LeadService/LeadService.Api/wwwroot/swagger.json)
- [FileStorageService API Documentation](../services/FileStorageService/Implementation-Guide.md)

### **Architecture Patterns**
- [Coding Instructions](../../.github/copilot-instructions.md)
- [Clean Architecture Implementation](../ARCHITECTURE_OVERVIEW.md)
- [CQRS + Event Sourcing Patterns](../SYSTEM_DESIGN.md)

---

## ✅ **Next Actions**

1. **Team Review**: Schedule technical review meeting
2. **Decision Making**: Resolve decision points above
3. **Resource Planning**: Assign developers to phases
4. **Environment Setup**: Prepare development/testing environments
5. **Implementation Start**: Begin Phase 1 development

---

*Document prepared for technical review and team decision-making. All estimates and recommendations are subject to team discussion and approval.*