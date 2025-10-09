// Ignore Spelling: Metadata Unshare

namespace FileStorageService.Domain.Entities;

/// <summary>
/// Stores metadata for a file, including associations and sharing info.
/// </summary>
public sealed class FileMetadata
{
    public Guid FileId { get; private set; }
    public Guid OwnerId { get; private set; }
    public Guid? LeadSheetId { get; private set; }
    public List<string> Tags { get; private set; } = [];
    public List<Guid> SharedUserIds { get; private set; } = [];
    public List<FilePermission> Permissions { get; private set; } = [];
    public DateTime CreatedAt { get; private set; }
    public DateTime? LastAccessedAt { get; private set; }
    public string Name { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long Size { get; set; }
    public DateTime? Expiration { get; set; }
    public string Path { get; set; } = string.Empty;
    public bool IsUploadCompleted { get; private set; } = false;
    public DateTime? CompletedAt { get; private set; }

    // Parameterless constructor for serialization and mapping
    public FileMetadata() { }

    public FileMetadata(
        Guid fileId,
        Guid ownerId,
        Guid? leadSheetId,
        string name,
        List<string>? tags,
        List<Guid>? sharedUserIds,
        List<FilePermission>? permissions,
        DateTime createdAt,
        string path,
        string contentType)
    {
        FileId = fileId;
        OwnerId = ownerId;
        LeadSheetId = leadSheetId;
        Tags = tags ?? [];
        SharedUserIds = sharedUserIds ?? [];
        Permissions = permissions ?? [];
        CreatedAt = createdAt;
        Path = path;
        Name = name;
        ContentType = contentType;
    }

    public void UpdateLastAccessed(DateTime accessedAt) => LastAccessedAt = accessedAt;

    public void ShareWithUser(Guid userId)
    {
        if (!SharedUserIds.Contains(userId))
            SharedUserIds.Add(userId);
    }

    public void UnShareWithUser(Guid userId) => SharedUserIds.Remove(userId);

    public void SetNameContentTypeSize(string name, string contentType, long size)
    {
        Name = name;
        ContentType = contentType;
        Size = size;
    }

    public void SetExpiration(DateTime? expiration)
    {
        Expiration = expiration;
    }

    public void AddSharedUser(Guid userId)
    {
        if (!SharedUserIds.Contains(userId))
            SharedUserIds.Add(userId);
    }

    public void RemoveSharedUser(Guid userId)
    {
        SharedUserIds.Remove(userId);
    }

    public void SetPermissions(List<FilePermission> permissions)
    {
        Permissions = permissions ?? [];
    }

    public void SetLeadSheetId(Guid? leadSheetId)
    {
        LeadSheetId = leadSheetId;
    }

    public void SetCreatedAt(DateTime createdAt)
    {
        CreatedAt = createdAt;
    }

    public void SetOwnerId(Guid ownerId)
    {
        OwnerId = ownerId;
    }

    public void SetFileId(Guid fileId)
    {
        FileId = fileId;
    }

    /// <summary>
    /// Updates the tags for this file
    /// </summary>
    public void UpdateTags(List<string> tags)
    {
        Tags = tags ?? [];
    }

    /// <summary>
    /// Marks the file upload as completed after successful pre-signed URL upload.
    /// Updates status and actual file size for tracking.
    /// </summary>
    public void MarkAsCompleted(long? actualFileSize = null)
    {
        IsUploadCompleted = true;
        CompletedAt = DateTime.UtcNow;
        if (actualFileSize.HasValue)
        {
            Size = actualFileSize.Value;
        }
    }
}