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
    public List<string> Tags { get; private set; }
    public List<Guid> SharedUserIds { get; private set; }
    public List<FilePermission> Permissions { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? LastAccessedAt { get; private set; }
    public string Name { get; set; }
    public string ContentType { get; set; }
    public long Size { get; set; }
    public DateTime? Expiration { get; set; }
    public string Path { get; set; }

    // Parameterless constructor for serialization and mapping
    public FileMetadata() {}

    public FileMetadata(
        Guid fileId,
        Guid ownerId,
        Guid? leadSheetId,
        List<string>? tags,
        List<Guid>? sharedUserIds,
        List<FilePermission>? permissions,
        DateTime createdAt,
        string path)
    {
        FileId = fileId;
        OwnerId = ownerId;
        LeadSheetId = leadSheetId;
        Tags = tags ?? new List<string>();
        SharedUserIds = sharedUserIds ?? new List<Guid>();
        Permissions = permissions ?? new List<FilePermission>();
        CreatedAt = createdAt;
        Path = path;
    }

    public void UpdateLastAccessed(DateTime accessedAt) => LastAccessedAt = accessedAt;
    public void ShareWithUser(Guid userId)
    {
        if (!SharedUserIds.Contains(userId))
            SharedUserIds.Add(userId);
    }
    public void UnshareWithUser(Guid userId) => SharedUserIds.Remove(userId);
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
        Permissions = permissions ?? new List<FilePermission>();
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
}