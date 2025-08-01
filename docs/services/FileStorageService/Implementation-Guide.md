# FileStorageService Implementation Guide

Comprehensive implementation guide for the FileStorageService in the LeadSheet E-commerce platform following Clean Architecture + CQRS + DDD patterns.

## 📋 **Service Overview**

FileStorageService manages all file operations across the platform using MinIO S3-compatible storage with proper business context and cross-service coordination.

### **Core Responsibilities**
- File upload/download operations
- File metadata management
- Cross-service file operations (watermarking, conversions)
- File lifecycle management (expiration, cleanup)
- Business-aligned file organization

### **Key Design Patterns**
- **Clean Architecture**: Api → Application → Domain → Infrastructure
- **CQRS**: Command/Query separation with MediatR
- **DDD**: Rich domain models with value objects
- **Event-Driven**: Domain events for cross-service coordination

## 🏗️ **Clean Architecture Structure**

```
FileStorageService/
├── FileStorageService.Api/               # Presentation Layer
│   ├── Controllers/                      # REST API endpoints
│   ├── Middleware/                       # HTTP middleware
│   └── Program.cs                        # Service configuration
├── FileStorageService.Application/       # Application Layer
│   ├── Features/                         # CQRS handlers organized by feature
│   │   ├── Files/
│   │   │   ├── Upload/                   # Upload file command
│   │   │   ├── Download/                 # Download file query
│   │   │   ├── Delete/                   # Delete file command
│   │   │   └── GetMetadata/              # Get file metadata query
│   │   ├── Auth/                         # User validation
│   │   └── Processing/                   # File processing operations
│   ├── Common/                           # Application services
│   ├── Events/                           # Event handlers
│   └── Interfaces/                       # Application contracts
├── FileStorageService.Domain/            # Domain Layer
│   ├── Entities/                         # Domain entities
│   ├── ValueObjects/                     # Domain value objects
│   ├── Events/                           # Domain events
│   ├── Repositories/                     # Repository interfaces
│   └── Services/                         # Domain services
└── FileStorageService.Infrastructure/    # Infrastructure Layer
    ├── Persistence/                      # Entity Framework
    ├── Storage/                          # MinIO implementation
    ├── Messaging/                        # RabbitMQ integration
    └── ExternalServices/                 # HTTP clients
```

## 🎯 **Domain Layer Implementation**

### **Core Entities**
```csharp
// Domain/Entities/StoredFile.cs
public sealed class StoredFile : AggregateRoot<FileId>
{
    public ObjectKey ObjectKey { get; private set; }
    public EntityReference EntityRef { get; private set; }
    public FilePurpose Purpose { get; private set; }
    public FileMetadata Metadata { get; private set; }
    public AccessPolicy AccessPolicy { get; private set; }
    public FileStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? ExpiresAt { get; private set; }
    public bool IsReplaced { get; private set; }

    private StoredFile() { } // EF constructor

    public StoredFile(
        ObjectKey objectKey,
        EntityReference entityRef,
        FilePurpose purpose,
        FileMetadata metadata,
        AccessPolicy accessPolicy)
    {
        Id = FileId.New();
        ObjectKey = objectKey ?? throw new ArgumentNullException(nameof(objectKey));
        EntityRef = entityRef ?? throw new ArgumentNullException(nameof(entityRef));
        Purpose = purpose ?? throw new ArgumentNullException(nameof(purpose));
        Metadata = metadata ?? throw new ArgumentNullException(nameof(metadata));
        AccessPolicy = accessPolicy ?? throw new ArgumentNullException(nameof(accessPolicy));
        Status = FileStatus.Uploading;
        CreatedAt = DateTime.UtcNow;
        ExpiresAt = purpose.ExpireAfter.HasValue ? CreatedAt.Add(purpose.ExpireAfter.Value) : null;

        AddDomainEvent(new FileUploadStartedEvent(Id, ObjectKey, EntityRef, Purpose));
    }

    public void MarkAsUploaded()
    {
        if (Status != FileStatus.Uploading)
            throw new InvalidOperationException($"Cannot mark file as uploaded when status is {Status}");

        Status = FileStatus.Available;
        AddDomainEvent(new FileUploadCompletedEvent(Id, ObjectKey, EntityRef, Purpose));
    }

    public void MarkAsReplaced(StoredFile replacementFile)
    {
        if (!Purpose.IsReplaceable)
            throw new InvalidOperationException($"Files with purpose '{Purpose.Value}' cannot be replaced");

        IsReplaced = true;
        Status = FileStatus.Replaced;
        AddDomainEvent(new FileReplacedEvent(Id, ObjectKey, replacementFile.Id, replacementFile.ObjectKey, EntityRef));
    }

    public void MarkAsDeleted()
    {
        Status = FileStatus.Deleted;
        AddDomainEvent(new FileDeletedEvent(Id, ObjectKey, EntityRef));
    }

    public bool IsExpired() => ExpiresAt.HasValue && ExpiresAt.Value <= DateTime.UtcNow;

    public bool CanBeAccessedBy(Guid userId) => AccessPolicy.CanAccess(userId);

    public void UpdateAccessPolicy(AccessPolicy newPolicy)
    {
        AccessPolicy = newPolicy ?? throw new ArgumentNullException(nameof(newPolicy));
        AddDomainEvent(new FileAccessPolicyUpdatedEvent(Id, ObjectKey, newPolicy));
    }
}
```

### **Value Objects**
```csharp
// Domain/ValueObjects/ObjectKey.cs
public sealed record ObjectKey
{
    public string Value { get; }

    public ObjectKey(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Object key cannot be null or empty", nameof(value));

        if (value.Length > 1024)
            throw new ArgumentException("Object key cannot exceed 1024 characters", nameof(value));

        if (!IsValidObjectKey(value))
            throw new ArgumentException("Invalid object key format", nameof(value));

        Value = value.ToLowerInvariant();
    }

    public EntityReference ExtractEntityReference()
    {
        var parts = Value.Split('/');
        if (parts.Length < 2)
            throw new InvalidOperationException("Cannot extract entity reference from object key");

        var entityType = parts[0];
        if (!Guid.TryParse(parts[1], out var entityId))
            throw new InvalidOperationException("Invalid entity ID in object key");

        return new EntityReference(new EntityType(entityType), entityId);
    }

    public string GetShardPrefix() => Value.Substring(0, Math.Min(2, Value.Length));

    private static bool IsValidObjectKey(string value)
    {
        // S3-compatible key validation
        return !value.StartsWith('/') &&
               !value.EndsWith('/') &&
               !value.Contains("//") &&
               value.All(c => char.IsLetterOrDigit(c) || "!-_.*'()/".Contains(c));
    }

    public static implicit operator string(ObjectKey objectKey) => objectKey.Value;
    public static implicit operator ObjectKey(string value) => new(value);
}

// Domain/ValueObjects/FileMetadata.cs
public sealed record FileMetadata
{
    public FileName Name { get; }
    public ContentType ContentType { get; }
    public FileSize Size { get; }
    public FileHash Hash { get; }
    public Dictionary<string, string> CustomProperties { get; }

    public FileMetadata(
        FileName name,
        ContentType contentType,
        FileSize size,
        FileHash hash,
        Dictionary<string, string>? customProperties = null)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        ContentType = contentType ?? throw new ArgumentNullException(nameof(contentType));
        Size = size ?? throw new ArgumentNullException(nameof(size));
        Hash = hash ?? throw new ArgumentNullException(nameof(hash));
        CustomProperties = customProperties ?? new Dictionary<string, string>();
    }

    public bool IsImageFile() => ContentType.Value.StartsWith("image/");
    public bool IsAudioFile() => ContentType.Value.StartsWith("audio/");
    public bool IsPdfFile() => ContentType.Value == "application/pdf";
    public bool IsTextFile() => ContentType.Value.StartsWith("text/");
}

// Domain/ValueObjects/FilePurpose.cs
public sealed record FilePurpose
{
    public string Value { get; }
    public bool IsReplaceable { get; }
    public bool IsTemporary { get; }
    public TimeSpan? ExpireAfter { get; }

    public FilePurpose(string value, bool isReplaceable, bool isTemporary, TimeSpan? expireAfter)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Purpose value cannot be null or empty", nameof(value));

        Value = value.ToLowerInvariant();
        IsReplaceable = isReplaceable;
        IsTemporary = isTemporary;
        ExpireAfter = expireAfter;

        if (isTemporary && !expireAfter.HasValue)
            throw new ArgumentException("Temporary files must have an expiration time", nameof(expireAfter));
    }

    public static implicit operator string(FilePurpose purpose) => purpose.Value;
}

// Domain/ValueObjects/AccessPolicy.cs
public sealed record AccessPolicy
{
    public AccessType Type { get; }
    public Guid? OwnerId { get; }
    public HashSet<Guid> AllowedUsers { get; }
    public HashSet<string> AllowedRoles { get; }

    public AccessPolicy(AccessType type, Guid? ownerId = null, IEnumerable<Guid>? allowedUsers = null, IEnumerable<string>? allowedRoles = null)
    {
        Type = type;
        OwnerId = ownerId;
        AllowedUsers = allowedUsers?.ToHashSet() ?? new HashSet<Guid>();
        AllowedRoles = allowedRoles?.ToHashSet() ?? new HashSet<string>();

        if (type == AccessType.Private && !ownerId.HasValue)
            throw new ArgumentException("Private access requires an owner ID", nameof(ownerId));
    }

    public bool CanAccess(Guid userId, IEnumerable<string>? userRoles = null)
    {
        return Type switch
        {
            AccessType.Public => true,
            AccessType.Private => OwnerId == userId,
            AccessType.Restricted => AllowedUsers.Contains(userId) || (userRoles?.Any(role => AllowedRoles.Contains(role)) ?? false),
            _ => false
        };
    }
}

public enum AccessType
{
    Public,
    Private,
    Restricted
}
```

### **Domain Events**
```csharp
// Domain/Events/FileEvents.cs
public sealed record FileUploadStartedEvent(
    FileId FileId,
    ObjectKey ObjectKey,
    EntityReference EntityRef,
    FilePurpose Purpose) : DomainEvent;

public sealed record FileUploadCompletedEvent(
    FileId FileId,
    ObjectKey ObjectKey,
    EntityReference EntityRef,
    FilePurpose Purpose) : DomainEvent;

public sealed record FileReplacedEvent(
    FileId OldFileId,
    ObjectKey OldObjectKey,
    FileId NewFileId,
    ObjectKey NewObjectKey,
    EntityReference EntityRef) : DomainEvent;

public sealed record FileDeletedEvent(
    FileId FileId,
    ObjectKey ObjectKey,
    EntityReference EntityRef) : DomainEvent;

public sealed record FileExpiredEvent(
    FileId FileId,
    ObjectKey ObjectKey,
    EntityReference EntityRef) : DomainEvent;

public sealed record FileAccessPolicyUpdatedEvent(
    FileId FileId,
    ObjectKey ObjectKey,
    AccessPolicy NewPolicy) : DomainEvent;
```

### **Domain Services**
```csharp
// Domain/Services/ObjectKeyGenerator.cs
public interface IObjectKeyGenerator
{
    ObjectKey GenerateObjectKey(EntityReference entityRef, FilePurpose purpose, FileId fileId, string fileExtension);
}

public class ObjectKeyGenerator : IObjectKeyGenerator
{
    public ObjectKey GenerateObjectKey(EntityReference entityRef, FilePurpose purpose, FileId fileId, string fileExtension)
    {
        var key = entityRef.Type.Value.ToLowerInvariant() switch
        {
            "user" => GenerateUserFileKey(entityRef.Id, purpose.Value, fileId, fileExtension),
            "leadsheet" => GenerateLeadsheetFileKey(entityRef.Id, purpose.Value, fileId, fileExtension),
            "product" => GenerateProductFileKey(entityRef.Id, purpose.Value, fileId, fileExtension),
            "order" => GenerateOrderFileKey(entityRef.Id, purpose.Value, fileId, fileExtension),
            _ => GenerateGenericFileKey(entityRef.Type.Value, entityRef.Id, purpose.Value, fileId, fileExtension)
        };

        return new ObjectKey(key);
    }

    private static string GenerateUserFileKey(Guid userId, string purpose, FileId fileId, string extension)
    {
        return purpose switch
        {
            "avatar" => $"users/{userId}/avatar/{fileId}{extension}",
            "audio" => $"users/{userId}/audio/{fileId}{extension}",
            "temp" => $"users/{userId}/temp/{fileId}{extension}",
            _ => $"users/{userId}/{purpose}/{fileId}{extension}"
        };
    }

    private static string GenerateLeadsheetFileKey(Guid leadsheetId, string purpose, FileId fileId, string extension)
    {
        return purpose switch
        {
            "main" => $"leadsheets/{leadsheetId}/main/{fileId}{extension}",
            "audio" => $"leadsheets/{leadsheetId}/audio/{fileId}{extension}",
            "processing" => $"leadsheets/{leadsheetId}/processing/{fileId}{extension}",
            _ => $"leadsheets/{leadsheetId}/{purpose}/{fileId}{extension}"
        };
    }

    // Additional key generation methods...
}

// Domain/Services/FileValidator.cs
public interface IFileValidator
{
    ValidationResult ValidateFile(Stream fileContent, FileMetadata metadata, FilePurpose purpose);
}

public class FileValidator : IFileValidator
{
    private static readonly Dictionary<string, long> MaxFileSizes = new()
    {
        { "avatar", 5 * 1024 * 1024 }, // 5MB
        { "audio", 50 * 1024 * 1024 }, // 50MB
        { "main", 100 * 1024 * 1024 }, // 100MB
        { "temp", 10 * 1024 * 1024 } // 10MB
    };

    private static readonly Dictionary<string, string[]> AllowedContentTypes = new()
    {
        { "avatar", new[] { "image/jpeg", "image/png", "image/gif" } },
        { "audio", new[] { "audio/mpeg", "audio/mp3", "audio/wav", "audio/m4a" } },
        { "main", new[] { "application/pdf", "image/jpeg", "image/png" } }
    };

    public ValidationResult ValidateFile(Stream fileContent, FileMetadata metadata, FilePurpose purpose)
    {
        var errors = new List<string>();

        // Size validation
        if (MaxFileSizes.TryGetValue(purpose.Value, out var maxSize) && metadata.Size.Value > maxSize)
        {
            errors.Add($"File size ({metadata.Size.Value} bytes) exceeds maximum allowed size ({maxSize} bytes) for purpose '{purpose.Value}'");
        }

        // Content type validation
        if (AllowedContentTypes.TryGetValue(purpose.Value, out var allowedTypes) && !allowedTypes.Contains(metadata.ContentType.Value))
        {
            errors.Add($"Content type '{metadata.ContentType.Value}' is not allowed for purpose '{purpose.Value}'. Allowed types: {string.Join(", ", allowedTypes)}");
        }

        // Content validation (basic virus scanning, magic number validation, etc.)
        var contentValidation = ValidateFileContent(fileContent, metadata.ContentType);
        errors.AddRange(contentValidation);

        return new ValidationResult(!errors.Any(), errors);
    }

    private static List<string> ValidateFileContent(Stream content, ContentType contentType)
    {
        var errors = new List<string>();

        try
        {
            content.Position = 0;
            var buffer = new byte[512];
            var bytesRead = content.Read(buffer, 0, buffer.Length);

            if (bytesRead > 0)
            {
                // Magic number validation
                if (!IsValidMagicNumber(buffer, contentType))
                {
                    errors.Add("File content does not match the declared content type");
                }
            }
        }
        catch (Exception)
        {
            errors.Add("Unable to validate file content");
        }
        finally
        {
            content.Position = 0;
        }

        return errors;
    }

    private static bool IsValidMagicNumber(byte[] buffer, ContentType contentType)
    {
        return contentType.Value switch
        {
            "image/jpeg" => buffer.Length >= 3 && buffer[0] == 0xFF && buffer[1] == 0xD8 && buffer[2] == 0xFF,
            "image/png" => buffer.Length >= 8 && buffer[0] == 0x89 && buffer[1] == 0x50 && buffer[2] == 0x4E && buffer[3] == 0x47,
            "application/pdf" => buffer.Length >= 4 && buffer[0] == 0x25 && buffer[1] == 0x50 && buffer[2] == 0x44 && buffer[3] == 0x46,
            _ => true // Skip validation for unknown types
        };
    }
}
```

## 🚀 **Application Layer Implementation**

### **Command Handlers**
```csharp
// Application/Features/Files/Upload/UploadFileCommand.cs
public sealed record UploadFileCommand : IRequest<FileResponseDto>
{
    public FileUploadDto File { get; init; } = null!;
    public string EntityType { get; init; } = null!;
    public Guid EntityId { get; init; }
    public string Purpose { get; init; } = null!;
    public Guid UserId { get; init; }
    public string AuthToken { get; init; } = null!;
}

public sealed record FileUploadDto
{
    public string Name { get; init; } = null!;
    public Stream Content { get; init; } = null!;
    public string ContentType { get; init; } = null!;
    public long Size { get; init; }
}

// Application/Features/Files/Upload/UploadFileHandler.cs
public sealed class UploadFileHandler : IRequestHandler<UploadFileCommand, FileResponseDto>
{
    private readonly IStoredFileRepository _fileRepository;
    private readonly IFileStorageService _storageService;
    private readonly IObjectKeyGenerator _objectKeyGenerator;
    private readonly IFileValidator _fileValidator;
    private readonly IUserServiceClient _userServiceClient;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<UploadFileHandler> _logger;

    public UploadFileHandler(
        IStoredFileRepository fileRepository,
        IFileStorageService storageService,
        IObjectKeyGenerator objectKeyGenerator,
        IFileValidator fileValidator,
        IUserServiceClient userServiceClient,
        IUnitOfWork unitOfWork,
        ILogger<UploadFileHandler> logger)
    {
        _fileRepository = fileRepository;
        _storageService = storageService;
        _objectKeyGenerator = objectKeyGenerator;
        _fileValidator = fileValidator;
        _userServiceClient = userServiceClient;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<FileResponseDto> Handle(UploadFileCommand request, CancellationToken cancellationToken)
    {
        // 1. Validate user authorization
        var isAuthorized = await _userServiceClient.ValidateUserAsync(request.UserId, request.AuthToken, cancellationToken);
        if (!isAuthorized)
            throw new UnauthorizedAccessException("User is not authorized to upload files");

        // 2. Create domain objects
        var entityRef = new EntityReference(new EntityType(request.EntityType), request.EntityId);
        var purpose = CreateFilePurpose(request.Purpose);
        var contentType = new ContentType(request.File.ContentType);
        var fileName = new FileName(request.File.Name);
        var fileSize = new FileSize(request.File.Size);

        // 3. Calculate file hash
        var hash = await CalculateFileHashAsync(request.File.Content, cancellationToken);
        var metadata = new FileMetadata(fileName, contentType, fileSize, hash);

        // 4. Validate file
        var validationResult = _fileValidator.ValidateFile(request.File.Content, metadata, purpose);
        if (!validationResult.IsValid)
            throw new ValidationException($"File validation failed: {string.Join(", ", validationResult.Errors)}");

        // 5. Check for existing file with same purpose (for replaceable files)
        StoredFile? existingFile = null;
        if (purpose.IsReplaceable)
        {
            existingFile = await _fileRepository.GetByEntityAndPurposeAsync(entityRef, purpose, cancellationToken);
        }

        // 6. Generate object key and create file entity
        var fileId = FileId.New();
        var objectKey = _objectKeyGenerator.GenerateObjectKey(entityRef, purpose, fileId, GetFileExtension(fileName.Value));
        var accessPolicy = CreateAccessPolicy(request.EntityType, request.UserId);
        
        var storedFile = new StoredFile(objectKey, entityRef, purpose, metadata, accessPolicy);

        // 7. Upload to storage
        await _storageService.UploadFileAsync(objectKey, request.File.Content, contentType, fileSize, cancellationToken);

        // 8. Save to database
        await _fileRepository.AddAsync(storedFile, cancellationToken);

        // 9. Mark existing file as replaced if applicable
        if (existingFile != null)
        {
            existingFile.MarkAsReplaced(storedFile);
            await _fileRepository.UpdateAsync(existingFile, cancellationToken);
        }

        // 10. Mark file as uploaded
        storedFile.MarkAsUploaded();

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("File uploaded successfully: {ObjectKey} for entity {EntityType}:{EntityId}",
            objectKey.Value, entityRef.Type.Value, entityRef.Id);

        return MapToResponseDto(storedFile);
    }

    private static FilePurpose CreateFilePurpose(string purposeValue)
    {
        return purposeValue.ToLowerInvariant() switch
        {
            "avatar" => new FilePurpose("avatar", isReplaceable: true, isTemporary: false, null),
            "audio" => new FilePurpose("audio", isReplaceable: true, isTemporary: false, null),
            "temp" => new FilePurpose("temp", isReplaceable: false, isTemporary: true, TimeSpan.FromHours(1)),
            "main" => new FilePurpose("main", isReplaceable: false, isTemporary: false, null),
            "watermarked" => new FilePurpose("watermarked", isReplaceable: true, isTemporary: false, null),
            "processing" => new FilePurpose("processing", isReplaceable: false, isTemporary: true, TimeSpan.FromHours(1)),
            _ => new FilePurpose(purposeValue, isReplaceable: false, isTemporary: false, null)
        };
    }

    private static AccessPolicy CreateAccessPolicy(string entityType, Guid userId)
    {
        return entityType.ToLowerInvariant() switch
        {
            "user" => new AccessPolicy(AccessType.Private, userId),
            "leadsheet" => new AccessPolicy(AccessType.Public),
            "product" => new AccessPolicy(AccessType.Public),
            "order" => new AccessPolicy(AccessType.Private, userId),
            _ => new AccessPolicy(AccessType.Private, userId)
        };
    }

    private static async Task<FileHash> CalculateFileHashAsync(Stream content, CancellationToken cancellationToken)
    {
        content.Position = 0;
        using var sha256 = SHA256.Create();
        var hash = await sha256.ComputeHashAsync(content, cancellationToken);
        content.Position = 0;
        return new FileHash(Convert.ToHexString(hash).ToLowerInvariant());
    }

    private static string GetFileExtension(string fileName)
    {
        var extension = Path.GetExtension(fileName);
        return string.IsNullOrEmpty(extension) ? string.Empty : extension.ToLowerInvariant();
    }

    private static FileResponseDto MapToResponseDto(StoredFile file)
    {
        return new FileResponseDto
        {
            FileId = file.Id.Value,
            ObjectKey = file.ObjectKey.Value,
            Name = file.Metadata.Name.Value,
            ContentType = file.Metadata.ContentType.Value,
            Size = file.Metadata.Size.Value,
            Hash = file.Metadata.Hash.Value,
            Purpose = file.Purpose.Value,
            Status = file.Status.ToString(),
            CreatedAt = file.CreatedAt,
            ExpiresAt = file.ExpiresAt,
            DownloadUrl = $"/api/files/{file.Id.Value}/download"
        };
    }
}
```

### **Query Handlers**
```csharp
// Application/Features/Files/Download/DownloadFileQuery.cs
public sealed record DownloadFileQuery : IRequest<FileDownloadResult>
{
    public Guid FileId { get; init; }
    public Guid UserId { get; init; }
    public string AuthToken { get; init; } = null!;
}

public sealed record FileDownloadResult
{
    public Stream Content { get; init; } = null!;
    public string ContentType { get; init; } = null!;
    public string FileName { get; init; } = null!;
    public long ContentLength { get; init; }
}

// Application/Features/Files/Download/DownloadFileHandler.cs
public sealed class DownloadFileHandler : IRequestHandler<DownloadFileQuery, FileDownloadResult>
{
    private readonly IStoredFileRepository _fileRepository;
    private readonly IFileStorageService _storageService;
    private readonly IUserServiceClient _userServiceClient;
    private readonly ILogger<DownloadFileHandler> _logger;

    public async Task<FileDownloadResult> Handle(DownloadFileQuery request, CancellationToken cancellationToken)
    {
        // 1. Validate user authorization
        var isAuthorized = await _userServiceClient.ValidateUserAsync(request.UserId, request.AuthToken, cancellationToken);
        if (!isAuthorized)
            throw new UnauthorizedAccessException("User is not authorized");

        // 2. Get file metadata
        var file = await _fileRepository.GetByIdAsync(new FileId(request.FileId), cancellationToken);
        if (file == null)
            throw new NotFoundException($"File with ID {request.FileId} not found");

        if (file.Status != FileStatus.Available)
            throw new InvalidOperationException($"File is not available for download. Status: {file.Status}");

        if (file.IsExpired())
            throw new InvalidOperationException("File has expired");

        // 3. Check access permissions
        if (!file.CanBeAccessedBy(request.UserId))
            throw new UnauthorizedAccessException("User does not have permission to access this file");

        // 4. Download from storage
        var contentStream = await _storageService.DownloadFileAsync(file.ObjectKey, cancellationToken);

        _logger.LogInformation("File downloaded: {ObjectKey} by user {UserId}", file.ObjectKey.Value, request.UserId);

        return new FileDownloadResult
        {
            Content = contentStream,
            ContentType = file.Metadata.ContentType.Value,
            FileName = file.Metadata.Name.Value,
            ContentLength = file.Metadata.Size.Value
        };
    }
}
```

### **Event Handlers**
```csharp
// Application/Events/FileUploadCompletedEventHandler.cs
public sealed class FileUploadCompletedEventHandler : INotificationHandler<FileUploadCompletedEvent>
{
    private readonly IIntegrationEventPublisher _eventPublisher;
    private readonly ILogger<FileUploadCompletedEventHandler> _logger;

    public async Task Handle(FileUploadCompletedEvent domainEvent, CancellationToken cancellationToken)
    {
        // Publish integration event to notify other services
        var integrationEvent = new FileUploadedIntegrationEvent(
            domainEvent.FileId.Value,
            domainEvent.ObjectKey.Value,
            domainEvent.EntityRef.Type.Value,
            domainEvent.EntityRef.Id,
            domainEvent.Purpose.Value,
            DateTime.UtcNow);

        await _eventPublisher.PublishAsync(integrationEvent, cancellationToken);

        _logger.LogInformation("Integration event published for file upload: {FileId}", domainEvent.FileId.Value);
    }
}

// Application/Events/FileReplacedEventHandler.cs
public sealed class FileReplacedEventHandler : INotificationHandler<FileReplacedEvent>
{
    private readonly IFileStorageService _storageService;
    private readonly ILogger<FileReplacedEventHandler> _logger;

    public async Task Handle(FileReplacedEvent domainEvent, CancellationToken cancellationToken)
    {
        try
        {
            // Delete the old file from storage
            await _storageService.DeleteFileAsync(domainEvent.OldObjectKey, cancellationToken);
            
            _logger.LogInformation("Old file deleted from storage: {ObjectKey}", domainEvent.OldObjectKey.Value);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete old file from storage: {ObjectKey}", domainEvent.OldObjectKey.Value);
            // Don't throw - this is a cleanup operation
        }
    }
}
```

## 🔧 **Infrastructure Layer Implementation**

### **MinIO Storage Service**
```csharp
// Infrastructure/Storage/MinioFileStorageService.cs
public sealed class MinioFileStorageService : IFileStorageService
{
    private readonly IMinioClient _minioClient;
    private readonly string _bucketName;
    private readonly ILogger<MinioFileStorageService> _logger;

    public MinioFileStorageService(IMinioClient minioClient, IConfiguration configuration, ILogger<MinioFileStorageService> logger)
    {
        _minioClient = minioClient;
        _bucketName = configuration[configuration["MinIO:BucketName"]] ?? throw new InvalidOperationException("MinIO bucket name not configured");
        _logger = logger;
    }

    public async Task<string> UploadFileAsync(ObjectKey objectKey, Stream content, ContentType contentType, FileSize fileSize, CancellationToken cancellationToken = default)
    {
        try
        {
            await EnsureBucketExistsAsync(cancellationToken);

            var putObjectArgs = new PutObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(objectKey.Value)
                .WithStreamData(content)
                .WithObjectSize(fileSize.Value)
                .WithContentType(contentType.Value);

            await _minioClient.PutObjectAsync(putObjectArgs, cancellationToken);

            _logger.LogInformation("File uploaded to MinIO: {ObjectKey}", objectKey.Value);
            return objectKey.Value;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to upload file to MinIO: {ObjectKey}", objectKey.Value);
            throw new StorageException($"Failed to upload file: {ex.Message}", ex);
        }
    }

    public async Task<Stream> DownloadFileAsync(ObjectKey objectKey, CancellationToken cancellationToken = default)
    {
        try
        {
            var memoryStream = new MemoryStream();
            
            var getObjectArgs = new GetObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(objectKey.Value)
                .WithCallbackStream(stream => stream.CopyTo(memoryStream));

            await _minioClient.GetObjectAsync(getObjectArgs, cancellationToken);
            
            memoryStream.Position = 0;
            
            _logger.LogInformation("File downloaded from MinIO: {ObjectKey}", objectKey.Value);
            return memoryStream;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to download file from MinIO: {ObjectKey}", objectKey.Value);
            throw new StorageException($"Failed to download file: {ex.Message}", ex);
        }
    }

    public async Task DeleteFileAsync(ObjectKey objectKey, CancellationToken cancellationToken = default)
    {
        try
        {
            var removeObjectArgs = new RemoveObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(objectKey.Value);

            await _minioClient.RemoveObjectAsync(removeObjectArgs, cancellationToken);

            _logger.LogInformation("File deleted from MinIO: {ObjectKey}", objectKey.Value);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete file from MinIO: {ObjectKey}", objectKey.Value);
            throw new StorageException($"Failed to delete file: {ex.Message}", ex);
        }
    }

    public async Task<bool> FileExistsAsync(ObjectKey objectKey, CancellationToken cancellationToken = default)
    {
        try
        {
            var statObjectArgs = new StatObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(objectKey.Value);

            await _minioClient.StatObjectAsync(statObjectArgs, cancellationToken);
            return true;
        }
        catch (ObjectNotFoundException)
        {
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to check file existence in MinIO: {ObjectKey}", objectKey.Value);
            throw new StorageException($"Failed to check file existence: {ex.Message}", ex);
        }
    }

    private async Task EnsureBucketExistsAsync(CancellationToken cancellationToken)
    {
        var bucketExistsArgs = new BucketExistsArgs().WithBucket(_bucketName);
        var exists = await _minioClient.BucketExistsAsync(bucketExistsArgs, cancellationToken);
        
        if (!exists)
        {
            var makeBucketArgs = new MakeBucketArgs().WithBucket(_bucketName);
            await _minioClient.MakeBucketAsync(makeBucketArgs, cancellationToken);
            _logger.LogInformation("Created MinIO bucket: {BucketName}", _bucketName);
        }
    }
}
```

### **Entity Framework Configuration**
```csharp
// Infrastructure/Persistence/FileStorageDbContext.cs
public sealed class FileStorageDbContext : DbContext
{
    public DbSet<StoredFile> Files { get; set; } = null!;

    public FileStorageDbContext(DbContextOptions<FileStorageDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // StoredFile configuration
        modelBuilder.Entity<StoredFile>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasConversion(id => id.Value, value => new FileId(value));

            entity.Property(e => e.ObjectKey).HasConversion(key => key.Value, value => new ObjectKey(value))
                  .HasMaxLength(1024).IsRequired();
            
            entity.OwnsOne(e => e.EntityRef, entityRef =>
            {
                entityRef.Property(er => er.Type).HasConversion(type => type.Value, value => new EntityType(value))
                         .HasColumnName("EntityType").HasMaxLength(50).IsRequired();
                entityRef.Property(er => er.Id).HasColumnName("EntityId").IsRequired();
            });

            entity.Property(e => e.Purpose).HasConversion(purpose => purpose.Value, value => new FilePurpose(value, false, false, null))
                  .HasMaxLength(50).IsRequired();

            entity.OwnsOne(e => e.Metadata, metadata =>
            {
                metadata.Property(m => m.Name).HasConversion(name => name.Value, value => new FileName(value))
                        .HasColumnName("FileName").HasMaxLength(255).IsRequired();
                metadata.Property(m => m.ContentType).HasConversion(ct => ct.Value, value => new ContentType(value))
                        .HasColumnName("ContentType").HasMaxLength(100).IsRequired();
                metadata.Property(m => m.Size).HasConversion(size => size.Value, value => new FileSize(value))
                        .HasColumnName("FileSize").IsRequired();
                metadata.Property(m => m.Hash).HasConversion(hash => hash.Value, value => new FileHash(value))
                        .HasColumnName("FileHash").HasMaxLength(64).IsRequired();
                metadata.Property(m => m.CustomProperties).HasConversion(
                    props => JsonSerializer.Serialize(props, (JsonSerializerOptions?)null),
                    json => JsonSerializer.Deserialize<Dictionary<string, string>>(json, (JsonSerializerOptions?)null) ?? new()
                ).HasColumnName("CustomProperties");
            });

            entity.OwnsOne(e => e.AccessPolicy, policy =>
            {
                policy.Property(p => p.Type).HasColumnName("AccessType").IsRequired();
                policy.Property(p => p.OwnerId).HasColumnName("OwnerId");
                policy.Property(p => p.AllowedUsers).HasConversion(
                    users => JsonSerializer.Serialize(users.ToList(), (JsonSerializerOptions?)null),
                    json => JsonSerializer.Deserialize<List<Guid>>(json, (JsonSerializerOptions?)null)?.ToHashSet() ?? new()
                ).HasColumnName("AllowedUsers");
                policy.Property(p => p.AllowedRoles).HasConversion(
                    roles => JsonSerializer.Serialize(roles.ToList(), (JsonSerializerOptions?)null),
                    json => JsonSerializer.Deserialize<List<string>>(json, (JsonSerializerOptions?)null)?.ToHashSet() ?? new()
                ).HasColumnName("AllowedRoles");
            });

            entity.Property(e => e.Status).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.ExpiresAt);
            entity.Property(e => e.IsReplaced).IsRequired();

            // Indexes
            entity.HasIndex(e => new { e.EntityRef.Type, e.EntityRef.Id, e.Purpose }).HasDatabaseName("IX_Files_EntityAndPurpose");
            entity.HasIndex(e => e.ObjectKey).IsUnique().HasDatabaseName("IX_Files_ObjectKey");
            entity.HasIndex(e => e.Status).HasDatabaseName("IX_Files_Status");
            entity.HasIndex(e => e.ExpiresAt).HasDatabaseName("IX_Files_ExpiresAt");
        });

        base.OnModelCreating(modelBuilder);
    }
}

// Infrastructure/Persistence/Repositories/StoredFileRepository.cs
public sealed class StoredFileRepository : IStoredFileRepository
{
    private readonly FileStorageDbContext _context;

    public StoredFileRepository(FileStorageDbContext context)
    {
        _context = context;
    }

    public async Task<StoredFile?> GetByIdAsync(FileId id, CancellationToken cancellationToken = default)
    {
        return await _context.Files.FirstOrDefaultAsync(f => f.Id == id, cancellationToken);
    }

    public async Task<StoredFile?> GetByObjectKeyAsync(ObjectKey objectKey, CancellationToken cancellationToken = default)
    {
        return await _context.Files.FirstOrDefaultAsync(f => f.ObjectKey == objectKey, cancellationToken);
    }

    public async Task<StoredFile?> GetByEntityAndPurposeAsync(EntityReference entityRef, FilePurpose purpose, CancellationToken cancellationToken = default)
    {
        return await _context.Files
            .Where(f => f.EntityRef.Type == entityRef.Type && f.EntityRef.Id == entityRef.Id && f.Purpose == purpose && !f.IsReplaced)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<StoredFile>> GetExpiredFilesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        return await _context.Files
            .Where(f => f.ExpiresAt.HasValue && f.ExpiresAt.Value <= now && f.Status == FileStatus.Available)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(StoredFile file, CancellationToken cancellationToken = default)
    {
        await _context.Files.AddAsync(file, cancellationToken);
    }

    public Task UpdateAsync(StoredFile file, CancellationToken cancellationToken = default)
    {
        _context.Files.Update(file);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(StoredFile file, CancellationToken cancellationToken = default)
    {
        _context.Files.Remove(file);
        return Task.CompletedTask;
    }
}
```

### **Service Registration**
```csharp
// Infrastructure/DependencyInjection.cs
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Database
        services.AddDbContext<FileStorageDbContext>(options =>
        {
            var connectionString = PostgresConnectionStringBuilder.BuildPostgresConnection(
                configuration, "FileStorageService");
            options.UseNpgsql(connectionString);
        });

        // MinIO
        services.AddMinio(config =>
        {
            var endpoint = configuration[configuration["MinIO:Endpoint"]];
            var accessKey = configuration[configuration["MinIO:AccessKey"]];
            var secretKey = configuration[configuration["MinIO:SecretKey"]];
            var useSSL = bool.Parse(configuration[configuration["MinIO:UseSSL"]] ?? "false");

            config.WithEndpoint(endpoint)
                  .WithCredentials(accessKey, secretKey);

            if (useSSL)
            {
                config.WithSSL();
            }
        });

        // Repositories
        services.AddScoped<IStoredFileRepository, StoredFileRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Domain Services
        services.AddScoped<IObjectKeyGenerator, ObjectKeyGenerator>();
        services.AddScoped<IFileValidator, FileValidator>();

        // Infrastructure Services
        services.AddScoped<IFileStorageService, MinioFileStorageService>();

        // External Services
        services.AddHttpClient<IUserServiceClient, UserServiceClient>((sp, client) =>
        {
            var uriProvider = sp.GetRequiredService<IServiceUriProvider>();
            client.BaseAddress = new Uri(uriProvider.GetServiceUri(ServiceNames.UserService));
        });

        // Background Services
        services.AddHostedService<FileCleanupBackgroundService>();

        return services;
    }
}
```

## 🎮 **API Layer Implementation**

### **Controllers**
```csharp
// Api/Controllers/FilesController.cs
[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class FilesController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<FilesController> _logger;

    public FilesController(IMediator mediator, ILogger<FilesController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    [HttpPost("upload")]
    [RequestSizeLimit(100_000_000)] // 100MB
    public async Task<ActionResult<FileResponseDto>> UploadFile([FromForm] UploadFileRequest request)
    {
        var userId = GetUserIdFromClaims();
        var authToken = GetAuthTokenFromHeaders();

        var command = new UploadFileCommand
        {
            File = new FileUploadDto
            {
                Name = request.File.FileName,
                Content = request.File.OpenReadStream(),
                ContentType = request.File.ContentType,
                Size = request.File.Length
            },
            EntityType = request.EntityType,
            EntityId = request.EntityId,
            Purpose = request.Purpose,
            UserId = userId,
            AuthToken = authToken
        };

        var result = await _mediator.Send(command);
        return Ok(result);
    }

    [HttpGet("{fileId}/download")]
    public async Task<IActionResult> DownloadFile(Guid fileId)
    {
        var userId = GetUserIdFromClaims();
        var authToken = GetAuthTokenFromHeaders();

        var query = new DownloadFileQuery
        {
            FileId = fileId,
            UserId = userId,
            AuthToken = authToken
        };

        var result = await _mediator.Send(query);

        return File(result.Content, result.ContentType, result.FileName);
    }

    [HttpDelete("{fileId}")]
    public async Task<IActionResult> DeleteFile(Guid fileId)
    {
        var userId = GetUserIdFromClaims();
        var authToken = GetAuthTokenFromHeaders();

        var command = new DeleteFileCommand
        {
            FileId = fileId,
            UserId = userId,
            AuthToken = authToken
        };

        await _mediator.Send(command);
        return NoContent();
    }

    [HttpGet("{fileId}/metadata")]
    public async Task<ActionResult<FileMetadataDto>> GetFileMetadata(Guid fileId)
    {
        var userId = GetUserIdFromClaims();
        var authToken = GetAuthTokenFromHeaders();

        var query = new GetFileMetadataQuery
        {
            FileId = fileId,
            UserId = userId,
            AuthToken = authToken
        };

        var result = await _mediator.Send(query);
        return Ok(result);
    }

    private Guid GetUserIdFromClaims()
    {
        var userIdClaim = User.FindFirst("sub")?.Value ?? User.FindFirst("userId")?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
            throw new UnauthorizedAccessException("Invalid user ID in token");
        return userId;
    }

    private string GetAuthTokenFromHeaders()
    {
        var authHeader = Request.Headers["Authorization"].FirstOrDefault();
        if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer "))
            throw new UnauthorizedAccessException("Missing or invalid authorization header");
        return authHeader[7..]; // Remove "Bearer " prefix
    }
}
```

## 🧪 **Testing Implementation**

### **Unit Tests**
```csharp
// Tests/Application/Features/Files/Upload/UploadFileHandlerTests.cs
public sealed class UploadFileHandlerTests
{
    private readonly Mock<IStoredFileRepository> _fileRepositoryMock;
    private readonly Mock<IFileStorageService> _storageServiceMock;
    private readonly Mock<IUserServiceClient> _userServiceClientMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly UploadFileHandler _handler;

    public UploadFileHandlerTests()
    {
        _fileRepositoryMock = new Mock<IStoredFileRepository>();
        _storageServiceMock = new Mock<IFileStorageService>();
        _userServiceClientMock = new Mock<IUserServiceClient>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();

        _handler = new UploadFileHandler(
            _fileRepositoryMock.Object,
            _storageServiceMock.Object,
            new ObjectKeyGenerator(),
            new FileValidator(),
            _userServiceClientMock.Object,
            _unitOfWorkMock.Object,
            Mock.Of<ILogger<UploadFileHandler>>());
    }

    [Fact]
    public async Task Handle_ValidAvatarUpload_ShouldUploadSuccessfully()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var fileContent = CreateTestImageStream();
        var command = new UploadFileCommand
        {
            File = new FileUploadDto
            {
                Name = "avatar.jpg",
                Content = fileContent,
                ContentType = "image/jpeg",
                Size = fileContent.Length
            },
            EntityType = "user",
            EntityId = userId,
            Purpose = "avatar",
            UserId = userId,
            AuthToken = "valid-token"
        };

        _userServiceClientMock.Setup(x => x.ValidateUserAsync(userId, "valid-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _storageServiceMock.Setup(x => x.UploadFileAsync(
                It.IsAny<ObjectKey>(),
                It.IsAny<Stream>(),
                It.IsAny<ContentType>(),
                It.IsAny<FileSize>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync("users/test-user/avatar/test-file.jpg");

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Purpose.Should().Be("avatar");
        result.ContentType.Should().Be("image/jpeg");

        _fileRepositoryMock.Verify(x => x.AddAsync(It.IsAny<StoredFile>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_UnauthorizedUser_ShouldThrowUnauthorizedAccessException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var command = new UploadFileCommand
        {
            File = new FileUploadDto { Name = "test.jpg", Content = Stream.Null, ContentType = "image/jpeg", Size = 1000 },
            EntityType = "user",
            EntityId = userId,
            Purpose = "avatar",
            UserId = userId,
            AuthToken = "invalid-token"
        };

        _userServiceClientMock.Setup(x => x.ValidateUserAsync(userId, "invalid-token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act & Assert
        await FluentActions.Invoking(() => _handler.Handle(command, CancellationToken.None))
            .Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task Handle_ReplaceableFile_ShouldReplaceExistingFile()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var existingFile = CreateTestStoredFile(userId, "avatar");
        var command = CreateTestUploadCommand(userId, "avatar");

        _userServiceClientMock.Setup(x => x.ValidateUserAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _fileRepositoryMock.Setup(x => x.GetByEntityAndPurposeAsync(
                It.IsAny<EntityReference>(),
                It.IsAny<FilePurpose>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingFile);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _fileRepositoryMock.Verify(x => x.UpdateAsync(existingFile, It.IsAny<CancellationToken>()), Times.Once);
        existingFile.IsReplaced.Should().BeTrue();
    }

    private static Stream CreateTestImageStream()
    {
        // Create a minimal JPEG header for testing
        var jpegHeader = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46 };
        return new MemoryStream(jpegHeader);
    }

    private static UploadFileCommand CreateTestUploadCommand(Guid userId, string purpose)
    {
        return new UploadFileCommand
        {
            File = new FileUploadDto
            {
                Name = "test.jpg",
                Content = CreateTestImageStream(),
                ContentType = "image/jpeg",
                Size = 1000
            },
            EntityType = "user",
            EntityId = userId,
            Purpose = purpose,
            UserId = userId,
            AuthToken = "valid-token"
        };
    }

    private static StoredFile CreateTestStoredFile(Guid userId, string purpose)
    {
        var objectKey = new ObjectKey($"users/{userId}/{purpose}/existing-file.jpg");
        var entityRef = new EntityReference(new EntityType("user"), userId);
        var filePurpose = new FilePurpose(purpose, isReplaceable: true, isTemporary: false, null);
        var metadata = new FileMetadata(
            new FileName("existing.jpg"),
            new ContentType("image/jpeg"),
            new FileSize(1000),
            new FileHash("hash123"));
        var accessPolicy = new AccessPolicy(AccessType.Private, userId);

        return new StoredFile(objectKey, entityRef, filePurpose, metadata, accessPolicy);
    }
}
```

### **Integration Tests**
```csharp
// Tests/Integration/FileUploadIntegrationTests.cs
public sealed class FileUploadIntegrationTests : IClassFixture<FileStorageServiceWebApplicationFactory>
{
    private readonly FileStorageServiceWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public FileUploadIntegrationTests(FileStorageServiceWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task UploadFile_ValidRequest_ShouldReturnSuccessResponse()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var authToken = _factory.GenerateTestJwtToken(userId);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authToken);

        var fileContent = CreateTestFileContent();
        var formData = new MultipartFormDataContent
        {
            { new StreamContent(fileContent), "file", "test-avatar.jpg" },
            { new StringContent("user"), "entityType" },
            { new StringContent(userId.ToString()), "entityId" },
            { new StringContent("avatar"), "purpose" }
        };

        // Act
        var response = await _client.PostAsync("/api/files/upload", formData);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var result = await response.Content.ReadFromJsonAsync<FileResponseDto>();
        result.Should().NotBeNull();
        result!.Purpose.Should().Be("avatar");
        result.Status.Should().Be("Available");
    }

    [Fact]
    public async Task DownloadFile_ValidRequest_ShouldReturnFileContent()
    {
        // Arrange
        var uploadResult = await UploadTestFile();
        var authToken = _factory.GenerateTestJwtToken(uploadResult.UserId);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authToken);

        // Act
        var response = await _client.GetAsync($"/api/files/{uploadResult.FileId}/download");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.Should().Be("image/jpeg");
        
        var content = await response.Content.ReadAsByteArrayAsync();
        content.Should().NotBeEmpty();
    }

    private async Task<(Guid FileId, Guid UserId)> UploadTestFile()
    {
        var userId = Guid.NewGuid();
        var authToken = _factory.GenerateTestJwtToken(userId);
        
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authToken);

        var fileContent = CreateTestFileContent();
        var formData = new MultipartFormDataContent
        {
            { new StreamContent(fileContent), "file", "test.jpg" },
            { new StringContent("user"), "entityType" },
            { new StringContent(userId.ToString()), "entityId" },
            { new StringContent("avatar"), "purpose" }
        };

        var response = await client.PostAsync("/api/files/upload", formData);
        var result = await response.Content.ReadFromJsonAsync<FileResponseDto>();
        
        return (result!.FileId, userId);
    }

    private static Stream CreateTestFileContent()
    {
        var jpegHeader = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46 };
        return new MemoryStream(jpegHeader);
    }
}
```

## 🔗 **Related Documentation**

- [File Storage Integration Guide](../../integration/File-Storage-Integration.md) - Cross-service file operations
- [Event-Driven Architecture](../../integration/Event-Driven-Architecture.md) - File-related events
- [Constants and Configuration](../../reference/Constants-and-Configuration.md) - File service constants
- [Database Management](../../operations/Database-Management.md) - File metadata persistence
