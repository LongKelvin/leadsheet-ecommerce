# FileStorageService System Design

## 1. Overview
FileStorageService is a microservice in the LeadSheet eCommerce platform responsible for secure file management, metadata, sharing, and event-driven integration. It is built using Clean Architecture and CQRS, with a strong separation between Application and Domain layers.

---

## 2. Layered Architecture

### Application Layer
- **Purpose:** Orchestrates business workflows, coordinates domain logic, integrates with external services, and enforces security and validation.
- **Structure:**
  - **Features/Files/**
    - **Upload:** `UploadFileCommand`, `UploadFileHandler`, `UploadFileValidator`
    - **Download:** `DownloadFileQuery`, `DownloadFileHandler`, `DownloadFileValidator`
    - **Delete:** `DeleteFileCommand`, `DeleteFileHandler`, `DeleteFileValidator`
    - **Share:** `ShareFileCommand`, `ShareFileHandler`, `ShareFileValidator`
    - **List:** `ListFilesQuery`, `ListFilesHandler`, `ListFilesValidator`
    - **Events/Handlers:** e.g., `UserDeletedEventHandler` (removes files for deleted users)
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

## 3. Key Design Principles
- **CQRS:** Commands for writes, queries for reads, each with dedicated handlers.
- **Manual Mapping:** No AutoMapper; all conversions are explicit for clarity and maintainability.
- **Validation:** Input validation at the command/query level using FluentValidation.
- **Event-Driven:** Publishes and consumes events for integration and side effects.
- **Security:** All operations require authorization, enforced via UserService and domain logic.
- **Extensibility:** Infrastructure is interface-driven for easy swapping (MinIO/Azure/AWS, PostgreSQL, RabbitMQ).

---

## 4. Developer Guidance for Infrastructure Implementation
- **Implement Interfaces:**
  - `IFileStorageService`: For object storage (MinIO/Azure/AWS)
  - `IMetadataRepository`: For metadata persistence (PostgreSQL)
  - `IEventPublisher`/`IEventConsumer`: For messaging (RabbitMQ)
  - External service clients (UserService, LeadSheetService)
- **Follow Contracts:**
  - Application layer should only depend on interfaces, not concrete infrastructure.
  - Domain layer must remain pure (no infrastructure dependencies).
- **Configuration:**
  - Use environment variables and config files for connection strings, credentials, and endpoints.
- **Testing:**
  - Unit test domain and application logic in isolation.
  - Use mocks for infrastructure in tests.
- **Event Handling:**
  - Implement event consumers for integration events (e.g., user deletion).
  - Ensure idempotency and error handling in event processing.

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
    (to be implemented)
  Tests/
```

---

## 6. Next Steps for Infrastructure
- Implement storage, database, and messaging providers in Infrastructure layer.
- Integrate with Docker Compose for local development.
- Add health checks, logging, and monitoring.
- Prepare for production deployment (Kubernetes, API Management, secrets management).

---

## 7. References
- [Clean Architecture](https://github.com/ardalis/CleanArchitecture)
- [CQRS Pattern](https://docs.microsoft.com/en-us/azure/architecture/patterns/cqrs)
- [Domain-Driven Design](https://domainlanguage.com/ddd/)
- [RabbitMQ](https://www.rabbitmq.com/)
- [MinIO](https://min.io/)
- [PostgreSQL](https://www.postgresql.org/)

---

## 8. Detailed Component Responsibilities

### Application Layer
- **Features/Files/Upload**
  - Validates file type, size, and user permissions.
  - Stores file in object storage via IFileStorageService.
  - Creates and saves FileMetadata in PostgreSQL via IMetadataRepository.
  - Publishes FileUploadedEvent to RabbitMQ.
- **Features/Files/Download**
  - Validates user access and permissions.
  - Retrieves FileMetadata and generates secure download URL.
  - Publishes FileAccessedEvent.
- **Features/Files/Delete**
  - Validates ownership/permissions.
  - Deletes file from object storage and metadata from DB.
  - Publishes FileDeletedEvent.
- **Features/Files/Share**
  - Validates sharing permissions.
  - Updates FileMetadata with shared users/permissions.
  - Publishes FileSharedEvent.
- **Features/Files/List**
  - Lists files for a user or lead sheet, with filtering and pagination.
- **Events/Handlers**
  - Handles integration events (e.g., UserDeletedEvent) to clean up files.

### Domain Layer
- **FileMetadata Entity**
  - Holds file ID, owner, lead sheet, tags, permissions, path, timestamps.
  - Enforces invariants (e.g., only owner can delete).
- **Bucket Entity**
  - Logical grouping for files (multi-tenant, organizational separation).
- **FilePermission Entity**
  - Manages access control and sharing logic.
- **Value Objects**
  - FilePath: Validates and encapsulates file path logic.
  - ContentType: Ensures valid MIME types.
  - FileSize: Validates size and extension.
- **Events**
  - Domain events for file actions, consumed by application/infrastructure.
- **Exceptions**
  - Custom exceptions for business rule violations.

---

## 9. Sequence Diagram: File Upload (Text)
```
User -> API Layer: POST /api/files/upload
API Layer -> Application Layer: UploadFileCommand
Application Layer -> UserService: ValidateUser
Application Layer -> Domain Layer: Validate business rules
Application Layer -> Infrastructure: Store file (MinIO/Azure/AWS)
Application Layer -> Infrastructure: Save metadata (PostgreSQL)
Application Layer -> Infrastructure: Publish FileUploadedEvent (RabbitMQ)
Application Layer -> API Layer: Return FileResponseDto
API Layer -> User: Success/Failure
```

## 10. Integration Flows
- **UserService**: Used for validating JWT tokens, user permissions, and handling user lifecycle events.
- **LeadSheetService**: Associates files with lead sheets, enforces business rules.
- **RabbitMQ**: Publishes/consumes events for decoupled integration.
- **API Gateway**: Handles authentication, routing, and forwards claims to services.

## 11. Error Handling
- **Validation Errors**: Returned as 400 Bad Request with details.
- **Authorization Errors**: Returned as 403 Forbidden.
- **Domain Errors**: Custom exceptions mapped to appropriate HTTP status codes.
- **Infrastructure Errors**: Logged, retried, or returned as 500 Internal Server Error.
- **Event Handling**: Idempotency and error handling in event consumers to avoid duplicate processing.

## 12. Security
- **Authentication**: JWT tokens validated via API Gateway and UserService.
- **Authorization**: Checked in Application layer using FilePermission and UserService.
- **Data Protection**: Secure storage endpoints, HTTPS enforced, credentials managed via secrets.
- **Audit Logging**: (Recommended) Log file access, sharing, and deletion actions.

## 13. Extensibility & Scalability
- **Add new features**: Create new folders under Features/Files (e.g., Move, Rename).
- **Swap infrastructure**: Implement interfaces for new storage, DB, or messaging providers.
- **Scale horizontally**: CQRS and event-driven design support scaling out handlers and consumers.
- **Observability**: Add tracing, metrics, and health checks for production readiness.

## 14. Example: FileMetadata Entity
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

## 15. Example: UploadFileCommand Handler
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
