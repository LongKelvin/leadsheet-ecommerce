# FileStorageService Infrastructure Layer Design

## 1. Overview
The Infrastructure layer connects the FileStorageService Application and Domain layers to external systems: object storage (MinIO/Azure/AWS), PostgreSQL, RabbitMQ, and optionally Redis. It implements domain interfaces, ensuring the Application layer remains technology-agnostic and testable.

---

## 2. Key Components & Responsibilities

### Object Storage (IFileStorageService)
- **MinioFileStorageService**: For local development (MinIO)
- **AzureBlobStorageService**: For production (Azure Blob Storage)
- **AwsS3StorageService**: For production (AWS S3)
- **Responsibilities**:
  - Upload, download, delete files
  - Generate secure URLs (pre-signed/SAS)
  - Handle provider selection via configuration
  - Implement retry policies (Polly)
  - Map storage errors to domain exceptions
  - Log operations and expose metrics

### Database (IMetadataRepository)
- **EfCoreMetadataRepository**: Uses Entity Framework Core for PostgreSQL
- **Responsibilities**:
  - Save, get, update, delete, list FileMetadata
  - Support filtering, pagination, and concurrency
  - Apply migrations for schema management
  - Log queries and expose metrics

### Messaging (IEventPublisher, IEventConsumer)
- **RabbitMQEventPublisher/Consumer**: Publishes and consumes domain/application events
- **Responsibilities**:
  - Publish events (FileUploaded, FileDeleted, etc.)
  - Consume integration events (UserDeleted)
  - Configure exchanges, queues, routing keys
  - Implement retry, dead-letter queues, idempotency
  - Log and monitor message throughput

### Caching (Optional, ICacheService)
- **RedisCacheService**: For caching metadata or secure URLs
- **Responsibilities**:
  - Get/set/remove cache entries
  - Set expiration, handle cache misses
  - Log cache operations

### Configuration & Dependency Injection
- Use environment variables and config files for credentials and endpoints
- Register all services in DI container
- Support provider selection via configuration

---

## 3. Folder Structure Example
```
Infrastructure/
├───Storage/
│   ├───MinIO/
│   │   └───MinioFileStorageService.cs
│   ├───Azure/
│   │   └───AzureBlobStorageService.cs
│   ├───AWS/
│   │   └───AwsS3StorageService.cs
├───Persistence/
│   ├───EfCoreMetadataRepository.cs
│   ├───Configurations/
│   │   └───FileMetadataConfiguration.cs
├───Messaging/
│   ├───RabbitMQEventPublisher.cs
│   ├───RabbitMQEventConsumer.cs
├───Caching/
│   └───RedisCacheService.cs
├───Configuration/
│   └───ServiceCollectionExtensions.cs
├───Common/
│   └───Constants/
│       └───InfrastructureConstants.cs
```

---

## 4. Configuration & Environment
- **Object Storage**: STORAGE__ENDPOINT, STORAGE__ACCESSKEY, STORAGE__SECRETKEY, STORAGE__BUCKET
- **Database**: DATABASE_CONNECTION_STRING
- **Messaging**: RABBITMQ__HOST, RABBITMQ__PORT
- **Caching**: REDIS__CONNECTION_STRING
- **Provider Selection**: Storage:Provider=MinIO/Azure/AWS
- **Secrets**: Use .env locally, Key Vault/Secrets Manager in production

---

## 5. Error Handling & Observability
- Map external errors to domain exceptions
- Implement retry policies for transient failures
- Log all operations (Serilog)
- Expose metrics (Prometheus)
- Add distributed tracing (OpenTelemetry)

---

## 6. Testing
- **Unit Tests**: Mock all interfaces for Application layer tests
- **Integration Tests**: Use Docker Compose/Testcontainers for real system tests

---

## 7. Production Readiness
- **Kubernetes**: For orchestration and scaling
- **API Management**: Azure API Management/AWS API Gateway
- **Managed Services**: Use managed PostgreSQL, RabbitMQ, Redis, Blob Storage
- **Observability**: Integrate with ELK, Prometheus, Grafana

---

## 8. Updated Docker Compose Notes
- Separate PostgreSQL instances for UserService and FileStorageService
- Health checks for all services
- Default bucket creation for MinIO
- Environment variables for all credentials
- Redis and RedisInsight for optional caching

---

## 9. Developer Guidance
- Implement all domain interfaces in Infrastructure
- Add comments and documentation for each component
- Align with Application layer use cases and Domain contracts
- Use DI and configuration for provider selection
- Ensure security and observability for all integrations
