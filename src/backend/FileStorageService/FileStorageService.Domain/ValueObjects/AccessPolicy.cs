namespace FileStorageService.Domain.ValueObjects;

/// <summary>
/// Represents access policy for a file with business rules.
/// </summary>
public sealed record AccessPolicy
{
    public bool IsPublic { get; }
    public Guid? OwnerId { get; }
    public IReadOnlyList<Guid> SharedWithUsers { get; }
    public AccessLevel Level { get; }

    public AccessPolicy(bool isPublic, Guid? ownerId, IReadOnlyList<Guid>? sharedWithUsers = null, AccessLevel level = AccessLevel.Read)
    {
        IsPublic = isPublic;
        OwnerId = ownerId;
        SharedWithUsers = sharedWithUsers ?? Array.Empty<Guid>();
        Level = level;

        // Business rules
        if (!isPublic && ownerId == null)
            throw new ArgumentException("Private files must have an owner.");
    }

    public bool CanAccess(Guid? userId)
    {
        if (IsPublic) return true;
        if (userId == null) return false;
        if (OwnerId == userId) return true;
        return SharedWithUsers.Contains(userId.Value);
    }

    public bool CanModify(Guid? userId)
    {
        if (userId == null) return false;
        return OwnerId == userId && Level >= AccessLevel.Write;
    }

    public bool CanDelete(Guid? userId)
    {
        if (userId == null) return false;
        return OwnerId == userId && Level >= AccessLevel.Full;
    }

    public static AccessPolicy Public() => new(isPublic: true, ownerId: null);
    public static AccessPolicy Private(Guid ownerId) => new(isPublic: false, ownerId: ownerId);
    public static AccessPolicy Shared(Guid ownerId, IReadOnlyList<Guid> sharedWith) => 
        new(isPublic: false, ownerId: ownerId, sharedWith);
}

public enum AccessLevel
{
    Read = 1,
    Write = 2,
    Full = 3
}
