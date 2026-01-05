namespace Shared.Messaging.Events;

/// <summary>
/// Event published when a file has been successfully uploaded.
/// Published by FileStorageService.
/// Consumed by LeadService, UserService.
/// </summary>
public record FileUploadedEvent
{
    public Guid FileId { get; init; }
    public string ObjectKey { get; init; } = string.Empty;
    public string FileName { get; init; } = string.Empty;
    public string ContentType { get; init; } = string.Empty;
    public long FileSize { get; init; }
    public Guid UploadedBy { get; init; }
    public DateTime UploadedAt { get; init; }
    public string EntityType { get; init; } = string.Empty;
    public Guid EntityId { get; init; }
    public string Purpose { get; init; } = string.Empty;
}

/// <summary>
/// Event published when a file has been deleted.
/// Published by FileStorageService.
/// Consumed by LeadService, UserService.
/// </summary>
public record FileDeletedEvent
{
    public Guid FileId { get; init; }
    public string ObjectKey { get; init; } = string.Empty;
    public string EntityType { get; init; } = string.Empty;
    public Guid EntityId { get; init; }
    public DateTime DeletedAt { get; init; }
}

/// <summary>
/// Event published when a file has been replaced.
/// Published by FileStorageService.
/// Consumed by LeadService, UserService.
/// </summary>
public record FileReplacedEvent
{
    public Guid OldFileId { get; init; }
    public Guid NewFileId { get; init; }
    public string OldObjectKey { get; init; } = string.Empty;
    public string NewObjectKey { get; init; } = string.Empty;
    public string EntityType { get; init; } = string.Empty;
    public Guid EntityId { get; init; }
    public DateTime ReplacedAt { get; init; }
}
