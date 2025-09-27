# File Storage Service

## System Design & Architecture

### 1. Architectural Overview
The File Storage Service is designed as a microservice using Clean Architecture and CQRS principles. The system is modular, testable, and highly maintainable, with clear separation of concerns between layers. It is cloud-agnostic and supports integration with multiple storage providers and external services.

#### Layers:
- **API Layer**: Exposes RESTful endpoints for file operations. Handles HTTP requests, authentication, and input validation. (Not included in this repo section, but expected in `Api/`)
- **Application Layer**: Contains business logic, CQRS handlers (commands/queries), DTOs, validators, events, and manual mappers. Coordinates workflows and integrates with domain and infrastructure.
- **Domain Layer**: Contains core business entities, value objects, domain events, and exceptions. Pure business logic, no dependencies on other layers.
- **Infrastructure Layer**: Implements interfaces for storage (MinIO/Azure/AWS), database (PostgreSQL), and messaging (RabbitMQ). Handles external integrations and persistence.

##### Architecture Diagram (Text-Based)
```
[Frontend]
    |
[API Gateway] -- JWT/Auth --> [API Layer]
    |
[Application Layer (CQRS, Features/Files)]
    |         |         |
[Domain]  [Infrastructure]  [RabbitMQ]
    |         |         |
[PostgreSQL] [MinIO/Azure/AWS] [Other Services]
```

### 2. Domain Model
- **Entities**:
  - `File`: Represents a stored file (may be a value object if only metadata is tracked).
  - `FileMetadata`: Stores metadata for each file (ID, owner, lead sheet, tags, permissions, path, etc.).
  - `Bucket`: Represents a logical storage bucket (for multi-tenant or organizational separation).
  - `FilePermission`: Encapsulates sharing and access control for files.
- **Value Objects**:
  - `FilePath`, `ContentType`, `FileSize`, `Permissions` (immutable, encapsulate validation and logic).
- **Events**:
  - `FileUploadedEvent`, `FileDeletedEvent`, `FileAccessedEvent`, `FileSharedEvent`, `UserDeletedEvent` (for integration and side effects).
- **Exceptions**:
  - Custom exceptions for domain errors (e.g., `FileNotFoundException`, `AccessDeniedException`).

### 3. Application Layer Design
- **CQRS**: All operations are split into Commands (write) and Queries (read), each with their own handler. This enables scalability and clear separation of concerns.
- **Manual Mapping**: All DTO/entity conversions are explicit, ensuring transparency and control over data flow.
- **Validation**: Uses FluentValidation for input validation at the command/query level.
- **Event Publishing**: Application events are published via RabbitMQ for integration with other services.
- **Integration**: Application layer interacts with UserService and LeadSheetService for authorization and business rules.

#### 3.1. Business Use Cases & Features
The Application layer is organized by features for modularity and scalability. Each feature contains its own commands, queries, handlers, DTOs, and validators.

**Features/Files/**
- **Upload**: `UploadFileCommand`, `UploadFileHandler`, `UploadFileValidator`
- **Download**: `DownloadFileQuery`, `DownloadFileHandler`, `DownloadFileValidator`
- **Delete**: `DeleteFileCommand`, `DeleteFileHandler`, `DeleteFileValidator`
- **Share**: `ShareFileCommand`, `ShareFileHandler`, `ShareFileValidator`
- **List**: `ListFilesQuery`, `ListFilesHandler`, `ListFilesValidator`
- **Events/Handlers**: e.g., `UserDeletedEventHandler` (removes files for deleted users)

Each handler coordinates validation, authorization, domain logic, storage, metadata, and event publishing.

#### 3.2. Folder Structure (Features-Based)
```
Application/
  Features/
    Files/
      Upload/
        UploadFileCommand.cs
        UploadFileHandler.cs
        UploadFileValidator.cs
      Download/
        DownloadFileQuery.cs
        DownloadFileHandler.cs
        DownloadFileValidator.cs
      Delete/
        DeleteFileCommand.cs
        DeleteFileHandler.cs
        DeleteFileValidator.cs
      Share/
        ShareFileCommand.cs
        ShareFileHandler.cs
        ShareFileValidator.cs
      List/
        ListFilesQuery.cs
        ListFilesHandler.cs
        ListFilesValidator.cs
      Events/
        Handlers/
          UserDeletedEventHandler.cs
    ...
  DTOs/
  Mappers/
  Interfaces/
  Common/
```

#### 3.3. Event Handling
- Event handlers (e.g., `UserDeletedEventHandler`) are located in `Features/Files/Events/Handlers`.
- They listen for integration events (e.g., user deletion) and trigger domain/application actions (e.g., file cleanup).
- Events are published/consumed via RabbitMQ for decoupled communication.

#### 3.4. Security
- All file operations require JWT-based authentication, validated via the API Gateway and UserService.
- The Application layer enforces permissions using the `FilePermission` entity and checks with UserService for authorization.
- Sharing and access control are managed through domain logic and explicit permission checks.

#### 3.5. Production Considerations
- **Deployment**: Use Kubernetes for orchestration in production environments.
- **API Management**: Integrate with Azure API Management or AWS API Gateway for secure, scalable API exposure.
- **Storage**: Use Azure Blob Storage or AWS S3 in production; MinIO for local/dev.
- **Observability**: Add logging, distributed tracing, and metrics for monitoring and diagnostics.
- **Secrets Management**: Use Azure Key Vault, AWS Secrets Manager, or similar for production secrets.

---

# File Storage Service

## Overview
The File Storage Service is a microservice within the LeadSheet eCommerce platform, designed to handle secure file storage, retrieval, sharing, and metadata management. It is built using Clean Architecture, CQRS, and .NET 9, and integrates with MinIO/Azure/AWS for object storage, PostgreSQL for metadata, and RabbitMQ for event-driven communication.

### Key Features
- **Upload/Download/Delete/Share Files**: Securely manage user files with permission checks and business rules.
- **Manual Mapping**: All DTO/entity conversions use explicit manual mappers for clarity and maintainability.
- **CQRS & MediatR**: Commands and queries are separated for scalability and maintainability.
- **Event-Driven**: Publishes and consumes events (e.g., file uploaded, user deleted) via RabbitMQ.
- **Integration**: Communicates with UserService and LeadSheetService for authorization and business logic.
- **Cloud Storage Agnostic**: Supports MinIO, Azure Blob Storage, or AWS S3 via the IFileStorageService interface.

## Architecture
- **Domain Layer**: Contains core entities (File, FileMetadata, Bucket, FilePermission), value objects, and domain events.
- **Application Layer**: Implements CQRS handlers, DTOs, validators, events, and manual mappers. Coordinates business logic and integration.
- **Infrastructure Layer**: (Not shown here) Implements storage, database, and messaging providers.
- **API Layer**: (Not shown here) Exposes REST endpoints for file operations.

## Folder Structure
```
FileStorageService/
  Api/                # API project (controllers, startup)
  Application/        # Application logic (CQRS, DTOs, handlers, events, mappers)
  Domain/             # Domain entities, value objects, events, exceptions
  Infrastructure/     # Storage, DB, messaging implementations
  Tests/              # Unit and integration tests
```

## Setup Instructions
1. **Clone the Repository**
   ```sh
   git clone <repo-url>
   cd leadsheet-ecommerce
   ```
2. **Configure Environment**
   - Set up PostgreSQL, MinIO/Azure/AWS, and RabbitMQ (see `devops/` for scripts).
   - Update connection strings and credentials in `appsettings.Development.json`.
3. **Build the Solution**
   ```sh
   dotnet build src/backend/FileStorageService/FileStorageService.Application/FileStorageService.Application.csproj
   ```
4. **Run the Service**
   - Use Docker Compose or run the API project directly:
   ```sh
   dotnet run --project src/backend/FileStorageService/FileStorageService.Api/FileStorageService.Api.csproj
   ```
5. **API Usage**
   - See `FileStorageService.Api.http` for example requests.
   - Endpoints: `/api/files/upload`, `/api/files/download`, `/api/files/delete`, `/api/files/share`, `/api/files/list`

## Design Decisions & Details
- **Manual Mapping**: No AutoMapper; all conversions are explicit for transparency.
- **Strong Typing**: All IDs use `Guid` for type safety.
- **Event-Driven**: Publishes domain events for file actions, and listens for user deletion events to clean up files.
- **Validation**: Uses FluentValidation for command/query validation.
- **Security**: All file operations require user authorization via UserService.
- **Extensibility**: Storage and metadata providers are interface-driven for easy swapping.

## Project Integration
- **UserService**: Validates user permissions and handles user-related events.
- **LeadSheetService**: Associates files with lead sheets and enforces business rules.
- **RabbitMQ**: Used for publishing and consuming integration events.

## Development & Contribution
- Follow Clean Architecture principles for new features.
- Add new commands/queries in the appropriate Application/Features folder.
- Write unit/integration tests in the `Tests/` folder.
- Use manual mappers for all DTO/entity conversions.

## Authors & Contact
- Main Author: LongKelvin
- Contributors: See repository commit history.

## License
This project is licensed under the MIT License.
