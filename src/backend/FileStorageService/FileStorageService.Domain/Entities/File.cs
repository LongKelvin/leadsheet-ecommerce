using FileStorageService.Domain.Enums;
using FileStorageService.Domain.ValueObjects;

namespace FileStorageService.Domain.Entities;

public sealed class File
{
    public Guid Id { get; private set; }
    public string FileName { get; private set; }
    public FileType FileType { get; private set; }
    public Guid OwnerId { get; private set; }
    public long Size { get; private set; }
    public List<string> Tags { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? ExpiresAt { get; private set; }
    public bool IsDeleted { get; private set; }
    public List<FilePermission> Permissions { get; private set; }
    public FileAccessLevel AccessLevel { get; private set; }

    public File()
    {
        Id = Guid.NewGuid();
        FileName = string.Empty;
        FileType = FileType.PDF; // Default type, can be changed later
        Tags = [];
        Permissions = [];
    }

    public File(string fileName, FileType fileType)
    {
        Id = Guid.NewGuid();
        FileName = fileName;
        FileType = fileType;
        Tags = [];
        Permissions = [];
    }

    public File(Guid id, string fileName, FileType fileType, Guid ownerId, long size, List<string>? tags, DateTime createdAt, DateTime? expiresAt, FileAccessLevel accessLevel)
    {
        Id = id;
        FileName = fileName;
        FileType = fileType;
        OwnerId = ownerId;
        Size = size;
        Tags = tags ?? [];
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
        IsDeleted = false;
        Permissions = [];
        AccessLevel = accessLevel;
        Validate();
    }

    private void Validate()
    {
        if (!FileType.IsSupported(FileName, Size))
            throw new InvalidOperationException($"File type or size not supported for {FileName}");
    }

    public bool CanBeAccessedBy(Guid userId, FileAccessRight right)
    {
        if (IsDeleted)
            return false;
        if (AccessLevel == FileAccessLevel.Public)
            return right == FileAccessRight.View || right == FileAccessRight.Download;
        if (OwnerId == userId)
            return true;
        if (AccessLevel == FileAccessLevel.Private)
            return Permissions.Any(p => p.UserId == userId && p.Access >= right);
        if (AccessLevel == FileAccessLevel.Restricted)
            return Permissions.Any(p => p.UserId == userId && p.Access >= right);
        return false;
    }

    public void GrantAccess(Guid userId, FileAccessRight right, Guid grantedBy)
    {
        if (OwnerId != grantedBy)
            throw new UnauthorizedAccessException("Only owner can grant access.");
        var existing = Permissions.FirstOrDefault(p => p.UserId == userId);
        if (existing != null)
            Permissions.Remove(existing);
        Permissions.Add(new FilePermission(userId, right, grantedBy, DateTime.UtcNow));
    }

    public void RevokeAccess(Guid userId, Guid revokedBy)
    {
        if (OwnerId != revokedBy)
            throw new UnauthorizedAccessException("Only owner can revoke access.");
        Permissions.RemoveAll(p => p.UserId == userId);
    }

    public void Delete(Guid deletedBy)
    {
        if (OwnerId != deletedBy)
            throw new UnauthorizedAccessException("Only owner can delete file.");
        IsDeleted = true;
    }
}