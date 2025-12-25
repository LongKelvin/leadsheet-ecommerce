using LeadService.Domain.Events;
using LeadService.Domain.Enums;

namespace LeadService.Domain.Events;

// Person Events
public record PersonCreatedEvent(Guid PersonId, string Name, string? Bio) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record PersonUpdatedEvent(Guid PersonId, string Name, string? OldBio, string? NewBio) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

// Genre Events  
public record GenreCreatedEvent(Guid GenreId, string Name, Guid? ParentId) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record GenreUpdatedEvent(Guid GenreId, string Name, string? OldName) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record GenreActivatedEvent(Guid GenreId, string Name) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record GenreDeactivatedEvent(Guid GenreId, string Name) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

// Tag Events
public record TagCreatedEvent(Guid TagId, string Name) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record TagUpdatedEvent(Guid TagId, string Name, string? OldName) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record TagActivatedEvent(Guid TagId, string Name) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record TagDeactivatedEvent(Guid TagId, string Name) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

// LeadSheet File Events
public record LeadSheetFileUploadedEvent(Guid FileId, Guid LeadSheetId, string FileType, string FileName, string MimeType, Guid UploadedBy) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetFileUploadCompletedEvent(Guid FileId, Guid LeadSheetId, string FileType, string FileName, string ObjectKey, Guid StorageFileId) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetFileReplacedEvent(Guid OldFileId, Guid LeadSheetId, Guid NewFileId, string FileType, string ObjectKey, string NewObjectKey, Guid ReplacedBy) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetFileDeactivatedEvent(Guid FileId, Guid LeadSheetId, string FileType, string FileName, Guid DeactivatedBy) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

// LeadSheet relationship events
public record LeadSheetPersonAddedEvent(Guid LeadSheetId, Guid PersonId, PersonRole Role, bool IsPrimary) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetPersonRemovedEvent(Guid LeadSheetId, Guid PersonId, PersonRole Role) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetGenreAddedEvent(Guid LeadSheetId, Guid GenreId, bool IsPrimary) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetGenreRemovedEvent(Guid LeadSheetId, Guid GenreId) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetTagAddedEvent(Guid LeadSheetId, Guid TagId, bool IsSystemGenerated) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetTagRemovedEvent(Guid LeadSheetId, Guid TagId) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetFileAddedEvent(Guid LeadSheetId, Guid FileId, FileType FileType, string FileName) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

public record LeadSheetFileRemovedEvent(Guid LeadSheetId, Guid FileId, FileType FileType) : IDomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}