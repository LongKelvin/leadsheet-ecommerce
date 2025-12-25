using FileStorageService.Domain.ValueObjects;
using FileStorageService.Domain.Events;

namespace FileStorageService.Domain.Entities;

/// <summary>
/// Rich domain entity representing a stored file with business logic.
/// Follows DDD principles with value objects and domain events.
/// </summary>
public sealed class StoredFile
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public Guid Id { get; private set; }
    public ObjectKey ObjectKey { get; private set; } = null!;
    public EntityReference EntityRef { get; private set; } = null!;
    public FilePurpose Purpose { get; private set; } = null!;
    public FileMetadata Metadata { get; private set; } = null!;
    public AccessPolicy AccessPolicy { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime? ExpiresAt { get; private set; }
    public bool IsReplaced { get; private set; }
    public Guid? ReplacedById { get; private set; }

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    // Private constructor for reconstruction from persistence
    private StoredFile() { }

    public StoredFile(
        ObjectKey objectKey,
        EntityReference entityRef,
        FilePurpose purpose,
        FileMetadata metadata,
        AccessPolicy accessPolicy)
    {
        Id = Guid.NewGuid();
        ObjectKey = objectKey ?? throw new ArgumentNullException(nameof(objectKey));
        EntityRef = entityRef ?? throw new ArgumentNullException(nameof(entityRef));
        Purpose = purpose ?? throw new ArgumentNullException(nameof(purpose));
        Metadata = metadata ?? throw new ArgumentNullException(nameof(metadata));
        AccessPolicy = accessPolicy ?? throw new ArgumentNullException(nameof(accessPolicy));
        CreatedAt = DateTime.UtcNow;
        
        // Set expiration based on purpose
        if (purpose.IsTemporary && purpose.ExpireAfter.HasValue)
        {
            ExpiresAt = CreatedAt.Add(purpose.ExpireAfter.Value);
        }

        // Raise domain event
        _domainEvents.Add(new FileStoredEvent(Id, ObjectKey, EntityRef, Purpose, CreatedAt));
    }

    /// <summary>
    /// Checks if the file is expired based on its purpose and creation time.
    /// </summary>
    public bool IsExpired()
    {
        return Purpose.IsExpired(CreatedAt) || 
               (ExpiresAt.HasValue && DateTime.UtcNow > ExpiresAt.Value);
    }

    /// <summary>
    /// Determines if this file can be replaced by another file.
    /// </summary>
    public bool CanBeReplacedBy(StoredFile newFile)
    {
        if (IsReplaced) return false;
        if (!Purpose.IsReplaceable) return false;
        
        // Must be same entity and purpose
        return EntityRef.Equals(newFile.EntityRef) && 
               Purpose.Value.Equals(newFile.Purpose.Value);
    }

    /// <summary>
    /// Marks this file as replaced by another file.
    /// </summary>
    public void MarkAsReplaced(Guid replacedById)
    {
        if (IsReplaced)
            throw new InvalidOperationException("File is already marked as replaced.");

        if (!Purpose.IsReplaceable)
            throw new InvalidOperationException($"Files with purpose '{Purpose.Value}' cannot be replaced.");

        IsReplaced = true;
        ReplacedById = replacedById;

        _domainEvents.Add(new FileReplacedEvent(Id, ObjectKey, replacedById, DateTime.UtcNow));
    }

    /// <summary>
    /// Updates the file's access policy.
    /// </summary>
    public void UpdateAccessPolicy(AccessPolicy newPolicy)
    {
        AccessPolicy = newPolicy ?? throw new ArgumentNullException(nameof(newPolicy));
        _domainEvents.Add(new FileAccessPolicyUpdatedEvent(Id, ObjectKey, newPolicy));
    }

    /// <summary>
    /// Checks if a user can access this file.
    /// </summary>
    public bool CanBeAccessedBy(Guid? userId)
    {
        if (IsReplaced) return false;
        if (IsExpired()) return false;
        return AccessPolicy.CanAccess(userId);
    }

    /// <summary>
    /// Checks if a user can modify this file.
    /// </summary>
    public bool CanBeModifiedBy(Guid? userId)
    {
        if (IsReplaced) return false;
        if (IsExpired()) return false;
        return AccessPolicy.CanModify(userId);
    }

    /// <summary>
    /// Checks if a user can delete this file.
    /// </summary>
    public bool CanBeDeletedBy(Guid? userId)
    {
        if (IsReplaced) return false;
        return AccessPolicy.CanDelete(userId);
    }

    /// <summary>
    /// Marks the file for deletion.
    /// </summary>
    public void MarkForDeletion(Guid deletedBy)
    {
        if (!CanBeDeletedBy(deletedBy))
            throw new UnauthorizedAccessException("User is not authorized to delete this file.");

        _domainEvents.Add(new FileMarkedForDeletionEvent(Id, ObjectKey, EntityRef, deletedBy, DateTime.UtcNow));
    }

    /// <summary>
    /// Creates a watermarked copy of this file for a specific user.
    /// Only applicable for certain file types like PDFs.
    /// </summary>
    public StoredFile CreateWatermarkedCopy(Guid forUserId, ObjectKey watermarkedKey)
    {
        if (Purpose != FilePurposes.MainScore)
            throw new InvalidOperationException("Only main score files can be watermarked.");

        var watermarkedEntityRef = new EntityReference(EntityRef.Type, EntityRef.Id);
        var watermarkedPurpose = FilePurposes.WatermarkedCopy;
        var watermarkedAccess = AccessPolicy.Private(forUserId);
        var watermarkedMetadata = new FileMetadata(
            Id,
            forUserId,
            null,
            Metadata.Name,
            new List<string> { "watermarked", $"userId:{forUserId}" },
            null,
            null,
            DateTime.UtcNow,
            watermarkedKey.ToString(),
            Metadata.ContentType);

        var watermarkedFile = new StoredFile(
            watermarkedKey,
            watermarkedEntityRef,
            watermarkedPurpose,
            watermarkedMetadata,
            watermarkedAccess);

        _domainEvents.Add(new WatermarkedFileCreatedEvent(
            Id, ObjectKey, watermarkedFile.Id, watermarkedKey, forUserId, DateTime.UtcNow));

        return watermarkedFile;
    }

    /// <summary>
    /// Clears domain events after they have been published.
    /// </summary>
    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }

    /// <summary>
    /// Factory method to create a file for user avatar.
    /// </summary>
    public static StoredFile CreateUserAvatar(Guid userId, string fileName, string mimeType, long sizeBytes)
    {
        var fileId = Guid.NewGuid();
        var extension = Path.GetExtension(fileName).TrimStart('.');
        var objectKey = ObjectKey.Create(EntityType.Users, userId, FilePurposes.Avatar, fileId, extension);
        var entityRef = new EntityReference(EntityType.Users, userId);
        var metadata = new FileMetadata(
            fileId,
            userId,
            null,
            fileName,
            new List<string>(),
            null,
            null,
            DateTime.UtcNow,
            objectKey.ToString(),
            mimeType);
        var accessPolicy = AccessPolicy.Private(userId);

        return new StoredFile(objectKey, entityRef, FilePurposes.Avatar, metadata, accessPolicy);
    }

    /// <summary>
    /// Factory method to create a temporary upload file.
    /// </summary>
    public static StoredFile CreateTempFile(Guid userId, string fileName, string mimeType, long sizeBytes)
    {
        var fileId = Guid.NewGuid();
        var extension = Path.GetExtension(fileName).TrimStart('.');
        var objectKey = ObjectKey.Create(EntityType.Users, userId, FilePurposes.TempUpload, fileId, extension);
        var entityRef = new EntityReference(EntityType.Users, userId);
        var metadata = new FileMetadata(
            fileId,
            userId,
            null,
            fileName,
            new List<string>(),
            null,
            null,
            DateTime.UtcNow,
            objectKey.ToString(),
            mimeType);
        var accessPolicy = AccessPolicy.Private(userId);

        return new StoredFile(objectKey, entityRef, FilePurposes.TempUpload, metadata, accessPolicy);
    }
}
