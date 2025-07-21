# FileStorageService Architecture Overview

## 1. Overview
FileStorageService is a microservice in the LeadSheet eCommerce platform responsible for secure file management, metadata, sharing, and event-driven integration. It is built using Clean Architecture and CQRS, with strong separation between Application, Domain, and Infrastructure layers.

---

## 2. Layered Architecture

### Application Layer
- **Purpose:** Orchestrates business workflows, coordinates domain logic, integrates with external services, and enforces security and validation.
- **Structure:**
  - **Features/Files/**
    - Upload: `UploadFileCommand`, `UploadFileHandler`, `UploadFileValidator`
    - Download: `DownloadFileQuery`, `DownloadFileHandler`, `DownloadFileValidator`
    - Delete: `DeleteFileCommand`, `DeleteFileHandler`, `DeleteFileValidator`
    - Share: `ShareFileCommand`, `ShareFileHandler`, `ShareFileValidator`
    - List: `ListFilesQuery`, `ListFilesHandler`, `ListFilesValidator`
    - Events/Handlers: e.g., `UserDeletedEventHandler` (removes files for deleted users)
  - **DTOs:** Data transfer objects for API and service boundaries.
  - **Manual Mappers:** Explicit conversion between DTOs and domain entities.
  - **Validators:** Input validation using FluentValidation.
  - **Interfaces:** Abstractions for storage, metadata, messaging, and external services.
  - **Common:** Shared constants, models, and helpers.
- **Workflow Example:**
  1. API receives request (e.g., upload).
  2. Application validates input and permissions (via UserService).
  3. Calls domain logic to enforce business rules.
  4. Interacts with infrastructure (storage, DB, messaging) via interfaces.
  5. Publishes/consumes events (RabbitMQ).
  6. Returns response DTO.

### Domain Layer
- **Purpose:** Encapsulates core business logic, rules, and invariants. No dependencies on infrastructure or external services.
- **Structure:**
  - **Entities:**
    - `FileMetadata`: Metadata for each file (ID, owner, lead sheet, tags, permissions, path, etc.)
    - `Bucket`: Logical storage grouping.
    - `FilePermission`: Access and sharing control.
  - **Value Objects:**
    - `FilePath`, `ContentType`, `FileSize`, `Permissions` (immutable, encapsulate validation)
  - **Events:**
    - `FileUploadedEvent`, `FileDeletedEvent`, `FileAccessedEvent`, `FileSharedEvent`, `UserDeletedEvent`
  - **Exceptions:**
    - Custom exceptions for domain errors (e.g., `FileNotFoundException`, `AccessDeniedException`)
- **Domain-Driven Design:**
  - Entities and value objects enforce business rules and invariants.
  - Events are raised for side effects and integration.

---

## 3. Infrastructure Layer
- **Purpose:** Implements domain interfaces to connect the Application layer to external systems (MinIO/Azure/AWS, PostgreSQL, RabbitMQ, Redis).
- **Structure:**
  - **Storage:**
    - `MinioFileStorageService` (local dev)
    - `AzureBlobStorageService` (production)
    - `AwsS3StorageService` (production)
    - Implements `IFileStorageService` for upload, download, delete, secure URL.
  - **Persistence:**
    - `EfCoreMetadataRepository` (PostgreSQL via EF Core)
    - Implements `IMetadataRepository` for CRUD and list operations.
    - `FileStorageDbContext`, `FileMetadataConfiguration` for schema and mapping.
  - **Messaging:**
    - `RabbitMQEventPublisher`, `RabbitMQEventConsumer` for event-driven integration.
    - Implements `IEventPublisher`, `IEventConsumer` for publish/subscribe.
  - **Caching:**
    - `RedisCacheService` (optional)
    - Implements `ICacheService` for metadata/URL caching.
  - **Configuration:**
    - `ServiceCollectionExtensions` for DI setup and health checks.
    - Uses environment variables/config for all credentials and endpoints.
  - **Common:**
    - Constants, helpers, and shared logic.
- **Responsibilities:**
  - Map external errors to domain exceptions.
  - Implement retry policies for transient failures.
  - Log all operations (Serilog).
  - Expose metrics (Prometheus).
  - Add distributed tracing (OpenTelemetry).

---

## 4. Key Design Principles
- **CQRS:** Commands for writes, queries for reads, each with dedicated handlers.
- **Manual Mapping:** No AutoMapper; all conversions are explicit for clarity and maintainability.
- **Validation:** Input validation at the command/query level using FluentValidation.
- **Event-Driven:** Publishes and consumes events for integration and side effects.
- **Security:** All operations require authorization, enforced via UserService and domain logic.
- **Extensibility:** Infrastructure is interface-driven for easy swapping (MinIO/Azure/AWS, PostgreSQL, RabbitMQ).

---

## 5. Example Folder Structure
```
FileStorageService/
  Api/
  Application/
    Features/
      Files/
        Upload/
        Download/
        Delete/
        Share/
        List/
        Events/
          Handlers/
    DTOs/
    Mappers/
    Interfaces/
    Common/
  Domain/
    Entities/
    ValueObjects/
    Events/
    Exceptions/
  Infrastructure/
    Storage/
      MinIO/
      Azure/
      AWS/
    Persistence/
      Configurations/
    Messaging/
    Caching/
    Configuration/
    Common/
  Tests/
```

---

## 6. Integration Flows
- **UserService:** Used for validating JWT tokens, user permissions, and handling user lifecycle events.
- **LeadSheetService:** Associates files with lead sheets, enforces business rules.
- **RabbitMQ:** Publishes/consumes events for decoupled integration.
- **API Gateway:** Handles authentication, routing, and forwards claims to services.

---

## 7. Error Handling & Observability
- Validation errors: 400 Bad Request
- Authorization errors: 403 Forbidden
- Domain errors: Custom exceptions mapped to HTTP status codes
- Infrastructure errors: Logged, retried, or 500 Internal Server Error
- Event handling: Idempotency and error handling in event consumers
- Logging: Serilog
- Metrics: Prometheus
- Tracing: OpenTelemetry

---

## 8. Security
- Authentication: JWT tokens validated via API Gateway and UserService
- Authorization: Checked in Application layer using FilePermission and UserService
- Data Protection: Secure storage endpoints, HTTPS enforced, credentials managed via secrets
- Audit Logging: Log file access, sharing, and deletion actions

---

## 9. Extensibility & Scalability
- Add new features: Create new folders under Features/Files (e.g., Move, Rename)
- Swap infrastructure: Implement interfaces for new storage, DB, or messaging providers
- Scale horizontally: CQRS and event-driven design support scaling out handlers and consumers
- Observability: Add tracing, metrics, and health checks for production readiness

---

## 10. Example: FileMetadata Entity
```csharp
public class FileMetadata {
    public Guid FileId { get; private set; }
    public Guid OwnerId { get; private set; }
    public Guid? LeadSheetId { get; private set; }
    public List<string> Tags { get; private set; }
    public List<Guid> SharedUserIds { get; private set; }
    public List<FilePermission> Permissions { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public string Path { get; set; }
    // ...business logic, invariants...
}
```

---

## 11. Example: UploadFileCommand Handler
```csharp
public class UploadFileHandler : IRequestHandler<UploadFileCommand, FileResponseDto> {
    public async Task<FileResponseDto> Handle(UploadFileCommand request, CancellationToken cancellationToken) {
        // Validate user
        // Validate file type/size
        // Store file in object storage
        // Save metadata
        // Publish event
        // Return response
    }
}
```

---

## 12. API Implementation Guidance
### Controllers to Implement
- `FilesController`: Main entry for file operations
- `HealthController`: For health checks and readiness probes
- `EventsController` (optional): For event-driven integration/testing

### Required Endpoints
- `POST /api/files/upload` — Upload a file
- `GET /api/files/{id}` — Download a file
- `DELETE /api/files/{id}` — Delete a file
- `POST /api/files/share` — Share a file with users
- `GET /api/files` — List files (filter by user, lead sheet, tags, etc.)
- `GET /api/files/{id}/url` — Get secure download URL
- `GET /api/health` — Health check endpoint

### Request/Response Models
- **UploadFileRequest**: file, metadata, leadSheetId, tags
- **UploadFileResponse**: fileId, url, metadata
- **DownloadFileResponse**: file stream, metadata
- **DeleteFileResponse**: success, message
- **ShareFileRequest**: fileId, userIds, permissions
- **ShareFileResponse**: success, message
- **ListFilesResponse**: files[], pagination
- **SecureUrlResponse**: url, expiresAt

### Validation
- Use FluentValidation for all request models
- Validate file type, size, permissions, required fields
- Return detailed validation errors (400 Bad Request)

### Error Handling
- Map domain/application exceptions to HTTP status codes
- Log all errors with context
- Return error details in response (problem details format)

### Security
- Require JWT authentication for all endpoints
- Enforce authorization checks for file access, sharing, and deletion
- Validate user claims and permissions via UserService

### Integration Patterns
- Use MediatR for command/query dispatch
- Publish domain events to RabbitMQ after file operations
- Consume integration events (e.g., user deletion) via background service
- Use DI for all service dependencies

### Observability
- Add logging for all API actions (Serilog)
- Expose health and readiness endpoints
- Integrate metrics and tracing (Prometheus, OpenTelemetry)

### NSwag
- Generate Swagger/OpenAPI spec for API documentation
- Create FileController config specific for NSwag that includes the Swagger/OpenAPI spec and can turn/generate the client code for the API. This will be used to generate the client code for the API.
### Example API Controller Skeleton
```csharp
[ApiController]
[Route("api/files")]
public class FilesController : ControllerBase {
    [HttpPost("upload")]
    public async Task<IActionResult> Upload([FromForm] UploadFileRequest request) {
        // Validate, call MediatR command, return response
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Download(Guid id) {
        // Validate, call MediatR query, return file stream
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id) {
        // Validate, call MediatR command, return response
    }

    [HttpPost("share")]
    public async Task<IActionResult> Share([FromBody] ShareFileRequest request) {
        // Validate, call MediatR command, return response
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] ListFilesQuery query) {
        // Validate, call MediatR query, return response
    }

    [HttpGet("{id}/url")]
    public async Task<IActionResult> GetSecureUrl(Guid id) {
        // Validate, call MediatR query, return response
    }
}
```

---

## 13. Next Steps for API Implementation
- Scaffold controllers and endpoints as above
- Integrate Application layer commands/queries with controllers
- Enforce authentication and authorization
- Validate inputs and map errors to HTTP responses
- Document API endpoints and request/response models (Swagger)
- Monitor and log all API actions

