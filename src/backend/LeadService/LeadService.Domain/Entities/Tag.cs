using LeadService.Domain.Events;
using LeadService.Domain.Exceptions;

namespace LeadService.Domain.Entities;

/// <summary>
/// Tag entity for flexible leadsheet categorization
/// Replaces JSON array of strings with proper entity relationships and usage tracking
/// </summary>
public class Tag
{
    private readonly List<IDomainEvent> _domainEvents = new();

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public int UsageCount { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    // Domain Events
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    // Private constructor for EF Core
    private Tag() { }

    public static Tag Create(string name, string? description = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Tag name cannot be null or empty");

        if (name.Length > 50)
            throw new DomainException("Tag name cannot exceed 50 characters");

        // Normalize tag name (lowercase, trim, replace spaces with dashes)
        var normalizedName = NormalizeName(name);

        var tag = new Tag
        {
            Id = Guid.NewGuid(),
            Name = normalizedName,
            Description = description?.Trim(),
            UsageCount = 0,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        tag._domainEvents.Add(new TagCreatedEvent(tag.Id, tag.Name));
        return tag;
    }

    public void Update(string name, string? description = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Tag name cannot be null or empty");

        if (name.Length > 50)
            throw new DomainException("Tag name cannot exceed 50 characters");

        var oldName = Name;
        Name = NormalizeName(name);
        Description = description?.Trim();
        UpdatedAt = DateTime.UtcNow;

        if (oldName != Name)
        {
            _domainEvents.Add(new TagUpdatedEvent(Id, Name, oldName));
        }
    }

    public void IncrementUsage()
    {
        UsageCount++;
        UpdatedAt = DateTime.UtcNow;
    }

    public void DecrementUsage()
    {
        if (UsageCount > 0)
        {
            UsageCount--;
            UpdatedAt = DateTime.UtcNow;
        }
    }

    public void Activate()
    {
        if (IsActive) return;

        IsActive = true;
        UpdatedAt = DateTime.UtcNow;
        _domainEvents.Add(new TagActivatedEvent(Id, Name));
    }

    public void Deactivate()
    {
        if (!IsActive) return;

        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
        _domainEvents.Add(new TagDeactivatedEvent(Id, Name));
    }

    public bool IsPopular => UsageCount >= 10;
    public bool IsUnused => UsageCount == 0;

    public void ClearDomainEvents() => _domainEvents.Clear();

    private static string NormalizeName(string name)
    {
        return name.Trim()
            .ToLowerInvariant()
            .Replace(' ', '-')
            .Replace('_', '-');
    }

    // Static factory methods for common tags
    public static Tag Beginner() => Create("beginner", "Suitable for beginner musicians");
    public static Tag Intermediate() => Create("intermediate", "For intermediate level musicians");
    public static Tag Advanced() => Create("advanced", "For advanced musicians");
    public static Tag Swing() => Create("swing", "Swing rhythm style");
    public static Tag Ballad() => Create("ballad", "Slow, emotional song");
    public static Tag UpTempo() => Create("up-tempo", "Fast-paced song");
    public static Tag Standard() => Create("standard", "Jazz standard repertoire");
    public static Tag Popular() => Create("popular", "Popular music");
}