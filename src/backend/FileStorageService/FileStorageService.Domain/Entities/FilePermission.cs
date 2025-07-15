using FileStorageService.Domain.Enums;

namespace FileStorageService.Domain.Entities;

public sealed class FilePermission(Guid userId, FileAccessRight access, Guid grantedBy, DateTime grantedAt)
{
    public Guid UserId { get; private set; } = userId;
    public FileAccessRight Access { get; private set; } = access;
    public Guid GrantedBy { get; private set; } = grantedBy;
    public DateTime GrantedAt { get; private set; } = grantedAt;
}