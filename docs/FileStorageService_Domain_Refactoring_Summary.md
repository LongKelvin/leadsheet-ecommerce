# FileStorageService Domain Layer Refactoring Summary

## 🎯 Completed Improvements

### 1. Enhanced Copilot Instructions
- Updated `.github/copilot-instructions.md` with FileStorageService-specific patterns
- Added object key design guidelines
- Documented domain-driven file management patterns
- Included event-driven file operations guidance

### 2. Rich Domain Value Objects Created

#### **ObjectKey** (`Domain/ValueObjects/ObjectKey.cs`)
```csharp
// Business-aligned MinIO key structure
ObjectKey.Create(EntityType.Users, userId, FilePurposes.Avatar, fileId, \"png\")
// Results in: \"users/{userId}/avatar/{fileId}.png\"
```
- **Features**: Structured MinIO path validation, entity extraction, shard support
- **Benefits**: Type-safe file paths, business-meaningful organization

#### **EntityType** (`Domain/ValueObjects/EntityType.cs`)
```csharp
// Microservice boundary alignment
EntityType.Users, EntityType.Leadsheets, EntityType.Products, EntityType.Orders
```
- **Features**: Known type validation, service boundary mapping
- **Benefits**: Clear ownership and service responsibility

#### **EntityReference** (`Domain/ValueObjects/EntityReference.cs`)
```csharp
// Links files to business entities
new EntityReference(EntityType.Users, userId)
```
- **Features**: Type-safe entity references, service boundary detection
- **Benefits**: Clear file-to-entity relationships

#### **FilePurpose** (`Domain/ValueObjects/FilePurpose.cs`)
```csharp
// Business rules embedded in purpose
FilePurposes.Avatar        // replaceable, non-temporary
FilePurposes.TempUpload    // non-replaceable, expires in 1 hour
FilePurposes.WatermarkedCopy // replaceable, non-temporary
```
- **Features**: Business rule enforcement, expiration logic, replaceability
- **Benefits**: Consistent file lifecycle management

#### **AccessPolicy** (`Domain/ValueObjects/AccessPolicy.cs`)
```csharp
// Fine-grained access control
AccessPolicy.Private(userId)  // Owner-only access
AccessPolicy.Public()         // Public access
AccessPolicy.Shared(owner, [user1, user2])  // Shared access
```
- **Features**: Multi-tenant security, granular permissions
- **Benefits**: Secure file access with clear authorization rules

### 3. Improved Domain Entity

#### **StoredFile** (`Domain/Entities/StoredFile.cs`)
- **Rich Domain Model**: Encapsulates business logic and invariants
- **Domain Events**: Publishes events for cross-service coordination
- **Factory Methods**: Type-safe file creation patterns
- **Business Methods**: `CanBeAccessedBy()`, `MarkAsReplaced()`, `IsExpired()`

### 4. Enhanced Domain Events

#### **Core Events**
- `FileStoredEvent` - File successfully stored
- `FileReplacedEvent` - File replaced by newer version
- `FileAccessPolicyUpdatedEvent` - Security policy changed
- `WatermarkedFileCreatedEvent` - Watermarked copy generated

#### **Integration Events**
- `UserAvatarUpdatedEvent` - Notify UserService of avatar changes
- `LeadsheetWatermarkedEvent` - Notify LeadService of watermarked files
- `FileExpiredEvent` - Trigger cleanup processes

### 5. Repository Interface

#### **IStoredFileRepository** (`Domain/Interfaces/IStoredFileRepository.cs`)
- Domain-driven repository pattern
- Rich query capabilities by entity, purpose, owner
- Support for expired file cleanup
- Aggregate root persistence

## 🏗️ Object Key Design Benefits

### **Scalable Structure**
```
leadsheet-files/
  users/{userId}/avatar/{fileId}.png
  users/{userId}/audio/{fileId}.mp3
  leadsheets/{leadsheetId}/main/{fileId}.pdf
  leadsheets/{leadsheetId}/watermarked/{userId}/{fileId}.pdf
  products/{productId}/image/{fileId}.jpg
```

### **Business Alignment**
- **Shallow prefixes**: Better performance at scale
- **Entity-specific paths**: Clear ownership boundaries  
- **Purpose-based organization**: Easy file type management
- **Microservice alignment**: Each service manages its file types

### **Scaling Features**
- **Shard prefix extraction**: `GetShardPrefix()` for horizontal scaling
- **Entity extraction**: Parse entity info from keys
- **Validation**: Business rule enforcement in key structure

## 🔄 Migration Path

### **Current Implementation**
The existing UploadFileHandler can be gradually migrated to use these new domain models:

1. **Phase 1**: Update interfaces and DTOs (✅ Completed)
2. **Phase 2**: Implement infrastructure layer with new repositories
3. **Phase 3**: Migrate existing data to new object key structure
4. **Phase 4**: Add event publishing and cross-service integration

### **Backwards Compatibility**
- New value objects can coexist with existing FilePath approach
- Gradual migration of existing files to new structure
- Dual repository support during transition

## 🎯 Next Steps

1. **Infrastructure Implementation**: Create PostgreSQL repositories using new domain models
2. **MinIO Service**: Update to use ObjectKey instead of FilePath
3. **Event Publishing**: Implement RabbitMQ integration for domain events
4. **File Migration**: Scripts to migrate existing files to new key structure
5. **Service Integration**: Update UserService/LeadService to handle file events

## 🏆 Architectural Benefits

### **Domain-Driven Design**
- Rich domain models with embedded business logic
- Clear separation of concerns between layers
- Type-safe operations with compile-time validation

### **Microservices Best Practices**
- Service boundary alignment in file organization
- Event-driven integration between services
- Clear ownership and responsibility patterns

### **Scalability & Performance**
- Shallow MinIO key structure for better performance
- Sharding support for horizontal scaling
- Efficient file organization for large datasets

### **Security & Multi-tenancy**
- Fine-grained access control with AccessPolicy
- User isolation and permission management
- Audit trail through domain events

This refactoring transforms the FileStorageService from a simple CRUD service into a rich, domain-driven component that properly models the business of file management in the LeadSheet e-commerce platform! 🚀
